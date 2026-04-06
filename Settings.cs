using System.Collections.Generic;

public static class Settings
{
    // モデル名
    public const string DefaultModel = "gemini-2.5-flash-lite";
    public const string JudgeModel = "gemini-2.5-pro";
    
    public class Pricing
    {
        // 200Kトークン以下の単価 (100万トークンあたり)
        public double InputLow { get; init; }
        public double CachedLow { get; init; }
        public double OutputLow { get; init; }

        // 200Kトークン超の単価 (100万トークンあたり)
        public double InputHigh { get; init; }
        public double CachedHigh { get; init; }
        public double OutputHigh { get; init; }
    }

    // モデルごとの価格（100万トークンあたりのドル）
    // ユーザー提供の正確な料金表に基づく
    public static readonly Dictionary<string, Pricing> ModelPricings = new()
    {
        ["gemini-2.5-pro"] = new Pricing 
        { 
            InputLow = 1.25, CachedLow = 0.13, OutputLow = 10.0,
            InputHigh = 2.50, CachedHigh = 0.25, OutputHigh = 15.0
        },
        ["gemini-2.5-flash"] = new Pricing 
        { 
            InputLow = 0.30, CachedLow = 0.03, OutputLow = 2.50,
            InputHigh = 0.30, CachedHigh = 0.03, OutputHigh = 2.50
        },
        ["gemini-2.5-flash-lite"] = new Pricing 
        { 
            InputLow = 0.10, CachedLow = 0.01, OutputLow = 0.40,
            InputHigh = 0.10, CachedHigh = 0.01, OutputHigh = 0.40
        }
    };

    // 該当するモデルがない場合のデフォルト価格（Flash-lite系）
    public static readonly Pricing DefaultPricing = ModelPricings["gemini-2.5-flash-lite"];
}
