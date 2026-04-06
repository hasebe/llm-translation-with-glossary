using System;
using System.Threading.Tasks;
using Google.GenAI;
using Google.GenAI.Types;

public static class ApproachA
{
    public static async Task RunAsync(string textFilePath, string glossaryFilePath, string cacheResourceName)
    {
        Console.WriteLine("--- アプローチA: 明示的なコンテキストキャッシュ版 (ハイブリッド版) ---");
        
        Console.WriteLine($"使用するキャッシュ名（ID）: {cacheResourceName}");
        
        // クライアントの初期化
        var client = new Client();
        
        // 翻訳対象のテキスト
        string textToTranslate = await System.IO.File.ReadAllTextAsync(textFilePath);
        Console.WriteLine($"元の文章: {textToTranslate}");
        
        string prompt = $"以下のテキストを、キャッシュされた用語集に従って英語に翻訳してください。\n適用した用語の一覧や、翻訳以外の説明は絶対に出力しないでください。翻訳結果のテキストのみを返してください。\n\n【テキスト】\n{textToTranslate}";

        Console.WriteLine("\n翻訳をリクエスト中...");
        
        try
        {
            var response = await client.Models.GenerateContentAsync(
                model: Settings.DefaultModel, 
                contents: prompt,
                config: new GenerateContentConfig
                {
                    CachedContent = cacheResourceName
                }
            );
            
            Console.WriteLine("\n=== 翻訳結果 ===");
            Console.WriteLine(response.Text ?? "[警告: 応答が空でした]");

            CostCalculator.PrintCostSummary(response, Settings.DefaultModel);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n[エラー] 翻訳中にエラーが発生しました: {ex.Message}");
        }
    }
}
