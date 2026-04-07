using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Google.GenAI;
using Google.GenAI.Types;

public static class ApproachB
{
    public static async Task RunAsync(string textFilePath, string glossaryFilePath)
    {
        Console.WriteLine("--- アプローチB: 暗黙的なコンテキストキャッシュ版 ---");
        
        // 外部の用語集ファイルを読み込む
        string glossaryContent = "";
        try
        {
            glossaryContent = await System.IO.File.ReadAllTextAsync(glossaryFilePath);
            Console.WriteLine($"[情報] {glossaryFilePath} から用語集を読み込みました。");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n[Error] {glossaryFilePath} の読み込みに失敗しました: {ex.Message}");
            return;
        }
        
        // クライアントの初期化
        var client = new Client();
        
        // 翻訳対象のテキスト
        string textToTranslate = await System.IO.File.ReadAllTextAsync(textFilePath);
        Console.WriteLine($"元の文章: {textToTranslate}");
        
        string systemInstruction = """
        あなたはプロのゲーム翻訳者です。
        与えられた日本語のゲームテキストを、提供された用語集に従って英語に翻訳してください。

        【厳守事項】
        1. 用語集に指定されている単語は、たとえ一般的でない訳（例: 剣 ＝ Iron Stick）であっても、必ず指定された通りに翻訳してください。
        2. 出力する文章は、指定された用語を除き、すべて自然な英語で記述してください。入力が日本語であっても、出力に日本語をそのまま残してはいけません。100%英語で出力してください。

        上記の用語集に従って翻訳してください。
        適用した用語の一覧や、翻訳以外の説明は絶対に出力しないでください。翻訳結果のテキストのみを返してください。
        """;

        Console.WriteLine("\n翻訳をリクエスト中 (暗黙的キャッシュを期待)...");
        
        try
        {
            var response = await client.Models.GenerateContentAsync(
                model: Settings.DefaultModel, 
                contents: new List<Content>
                {
                    new Content
                    {
                        Role = "user",
                        Parts = new List<Part>
                        {
                            new Part { Text = glossaryContent },
                            new Part { Text = $"\n\n【テキスト】\n{textToTranslate}" }
                        }
                    }
                },
                config: new GenerateContentConfig
                {
                    SystemInstruction = new Content
                    {
                        Parts = new List<Part> { new Part { Text = systemInstruction } }
                    }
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
