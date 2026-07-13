using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using DockMini.Helpers;

namespace DockMini.Modules;

public class FundMonitor
{
    private readonly DispatcherTimer _timer;
    private readonly HttpClient _httpClient;
    private readonly List<FundData> _funds = new();

    public List<FundData> Funds => _funds;
    public int RefreshIntervalSeconds { get; set; } = 60;

    // 事件：当基金数据更新时触发
    public event Action? DataUpdated;

    public class FundData
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal? Gszzl { get; set; } // 今日涨跌幅 (%)
        public string Gsz { get; set; } = string.Empty; // 今日估算净值
        public string Dwjz { get; set; } = string.Empty; // 昨日净值
        public string Gztime { get; set; } = string.Empty; // 更新时间
        public bool IsLoading { get; set; } = true;
        public bool HasError { get; set; } = false;

        // 用户输入的份额
        public decimal Share { get; set; } = 0;

        // 计算收益需要的昨日净值（从数据中获取）
        public decimal YesterdayNav { get; set; } = 0;

        // 预估今日收益金额
        public decimal EstimatedProfit => CalculateProfit();

        private decimal CalculateProfit()
        {
            if (Share <= 0 || YesterdayNav <= 0 || !Gszzl.HasValue)
                return 0;
            // 收益 = 份额 * 昨日净值 * 涨跌幅
            return Share * YesterdayNav * (Gszzl.Value / 100);
        }
    }

    public FundMonitor()
    {
        _httpClient = new HttpClient();
        _httpClient.Timeout = TimeSpan.FromSeconds(10);

        _timer = new DispatcherTimer();
        _timer.Interval = TimeSpan.FromSeconds(RefreshIntervalSeconds);
        _timer.Tick += Timer_Tick;
    }

    public void LoadFromSettings()
    {
        var settings = SettingsManager.Load();
        _funds.Clear();
        foreach (var fund in settings.Funds)
        {
            _funds.Add(new FundData
            {
                Code = fund.Code,
                Share = fund.Share
            });
        }
    }

    public void SaveToSettings()
    {
        var settings = SettingsManager.Load();
        settings.Funds.Clear();
        foreach (var fund in _funds)
        {
            settings.Funds.Add(new FundSettings
            {
                Code = fund.Code,
                Share = fund.Share
            });
        }
        SettingsManager.Save();
    }

    public void AddFund(string fundCode)
    {
        if (!_funds.Exists(f => f.Code == fundCode))
        {
            _funds.Add(new FundData { Code = fundCode });
            SaveToSettings();
        }
    }

    public void RemoveFund(string fundCode)
    {
        _funds.RemoveAll(f => f.Code == fundCode);
        SaveToSettings();
    }

    public void Start()
    {
        _timer.Start();
        _ = RefreshAllFundsAsync();
    }

    public void Stop()
    {
        _timer.Stop();
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        _ = RefreshAllFundsAsync();
    }

    public async Task RefreshAllFundsAsync()
    {
        foreach (var fund in _funds)
        {
            fund.IsLoading = true;
        }
        DataUpdated?.Invoke();

        foreach (var fund in _funds)
        {
            try
            {
                await RefreshFundAsync(fund);
                fund.HasError = false;
            }
            catch
            {
                fund.HasError = true;
            }
            finally
            {
                fund.IsLoading = false;
            }
        }

        DataUpdated?.Invoke();
    }

    private async Task RefreshFundAsync(FundData fund)
    {
        string url = $"https://fundgz.1234567.com.cn/js/{fund.Code}.js?rt={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();

        string content = await response.Content.ReadAsStringAsync();

        if (content.StartsWith("jsonpgz(") && content.EndsWith(");"))
        {
            string json = content.Substring(8, content.Length - 10);
            var data = JsonSerializer.Deserialize<FundApiData>(json);
            if (data != null)
            {
                fund.Name = data.Name;
                fund.Gsz = data.Gsz;
                fund.Gztime = data.Gztime;
                if (decimal.TryParse(data.Gszzl, out decimal gszzl))
                {
                    fund.Gszzl = gszzl;
                }
                // 昨日净值
                if (decimal.TryParse(data.Dwjz, out decimal dwjz))
                {
                    fund.YesterdayNav = dwjz;
                }
            }
        }
    }

    // 获取总收益
    public decimal GetTotalEstimatedProfit()
    {
        decimal total = 0;
        foreach (var fund in _funds)
        {
            total += fund.EstimatedProfit;
        }
        return total;
    }

    // 验证基金是否存在
    public async Task<bool> ValidateFundAsync(string fundCode)
    {
        try
        {
            string url = $"https://fundgz.1234567.com.cn/js/{fundCode}.js?rt={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();
            string content = await response.Content.ReadAsStringAsync();

            if (content.StartsWith("jsonpgz(") && content.EndsWith(");"))
            {
                string json = content.Substring(8, content.Length - 10);
                var data = JsonSerializer.Deserialize<FundApiData>(json);
                return data != null && !string.IsNullOrEmpty(data.Name);
            }
            return false;
        }
        catch
        {
            return false;
        }
    }

    // 设置刷新间隔（秒）
    public void SetRefreshInterval(int seconds)
    {
        RefreshIntervalSeconds = seconds;
        _timer.Interval = TimeSpan.FromSeconds(seconds);
    }

    private class FundApiData
    {
        [JsonPropertyName("fundcode")]
        public string FundCode { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("jzrq")]
        public string Jzrq { get; set; } = string.Empty;

        [JsonPropertyName("dwjz")]
        public string Dwjz { get; set; } = string.Empty;

        [JsonPropertyName("gsz")]
        public string Gsz { get; set; } = string.Empty;

        [JsonPropertyName("gszzl")]
        public string Gszzl { get; set; } = string.Empty;

        [JsonPropertyName("gztime")]
        public string Gztime { get; set; } = string.Empty;
    }
}
