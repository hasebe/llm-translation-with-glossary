using System;
using Google.GenAI.Types;

public static class CostCalculator
{
    public static void PrintCostSummary(GenerateContentResponse response, string modelName)
    {
        if (response.UsageMetadata != null)
        {
            int promptTokens = response.UsageMetadata.PromptTokenCount ?? 0;
            int candidateTokens = response.UsageMetadata.CandidatesTokenCount ?? 0;
            int cachedTokens = response.UsageMetadata.CachedContentTokenCount ?? 0;
            int normalPromptTokens = promptTokens - cachedTokens;

            var pricing = Settings.ModelPricings.TryGetValue(modelName, out var p) ? p : Settings.DefaultPricing;

            // 入力トークン数で200K超判定を行う
            bool isLongContext = promptTokens > 200000;

            double inputPrice = isLongContext ? pricing.InputHigh : pricing.InputLow;
            double cachedPrice = isLongContext ? pricing.CachedHigh : pricing.CachedLow;
            double outputPrice = isLongContext ? pricing.OutputHigh : pricing.OutputLow;

            double cost = (normalPromptTokens * inputPrice / 1000000) +
                          (cachedTokens * cachedPrice / 1000000) +
                          (candidateTokens * outputPrice / 1000000);

            Console.WriteLine("\n=== コストサマリー ===");
            Console.WriteLine($"- 使用モデル: {modelName}");
            Console.WriteLine($"- 入力トークン数: {promptTokens} (うちキャッシュ: {cachedTokens})");
            Console.WriteLine($"- 出力トークン数: {candidateTokens}");
            Console.WriteLine($"- コンテキスト階層: {(isLongContext ? ">200K" : "<=200K")}");
            Console.WriteLine($"- 推定コスト: ${cost:F6}");
        }
    }
}
