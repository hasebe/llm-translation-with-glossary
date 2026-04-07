using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Google.GenAI;
using Google.GenAI.Types;
using NMeCab.Specialized; // LibNMeCab.IpaDicBin の名前空間
using Ganss.Text; // Aho-Corasick の名前空間

public static class ApproachC
{
    public static async Task RunAsync(string textFilePath, string glossaryFilePath)
    {
        Console.WriteLine("--- アプローチC: 動的抽出 + 形態素解析 (LibNMeCab版) ---");
        
        // クライアントの初期化
        var client = new Client();
        
        // 翻訳対象のテキスト
        string textToTranslate = await System.IO.File.ReadAllTextAsync(textFilePath);
        Console.WriteLine($"元の文章: {textToTranslate}");
        
        // 用語の抽出 (共通メソッドの呼び出し)
        var extractedGlossary = await GlossaryService.ExtractTermsAsync(textToTranslate, glossaryFilePath);
        
        Console.WriteLine($"\n抽出された用語数: {extractedGlossary.Count}");
        foreach (var kvp in extractedGlossary)
        {
            Console.WriteLine($"  - {kvp.Key} -> {kvp.Value}");
        }
        
        // 3. プロンプトの構築
        string glossaryPromptText = "";
        foreach (var kvp in extractedGlossary)
        {
            glossaryPromptText += $"{kvp.Key} -> {kvp.Value}\n";
        }
        
        string systemInstruction = """
        あなたはプロのゲーム翻訳者です。
        与えられた日本語のゲームテキストを、提供された用語集に従って英語に翻訳してください。

        【厳守事項】
        1. 用語集に指定されている単語は、たとえ一般的でない訳（例: 剣 ＝ Iron Stick）であっても、必ず指定された通りに翻訳してください。
        2. 出力する文章は、指定された用語を除き、すべて自然な英語で記述してください。入力が日本語であっても、出力に日本語をそのまま残してはいけません。100%英語で出力してください。

        また、翻訳結果に加えて、どの用語を適用したかを applied_terms に記録し、翻訳に関して問題や注意点があれば flagged_issues に記載してください（なければ空文字）。
        """;

        string prompt = $"""
        【用語集】
        {glossaryPromptText}

        【テキスト】
        {textToTranslate}
        """;

        // Structured Outputs のためのスキーマ定義
        var config = new GenerateContentConfig
        {
            SystemInstruction = new Content
            {
                Parts = new List<Part> { new Part { Text = systemInstruction } }
            },
            ResponseMimeType = "application/json",
            ResponseSchema = new Schema
            {
                Type = Google.GenAI.Types.Type.Object,
                Properties = new Dictionary<string, Schema>
                {
                    ["translated_text"] = new Schema { Type = Google.GenAI.Types.Type.String, Description = "翻訳後の文章" },
                    ["applied_terms"] = new Schema
                    {
                        Type = Google.GenAI.Types.Type.Array,
                        Description = "適用した用語のリスト",
                        Items = new Schema
                        {
                            Type = Google.GenAI.Types.Type.Object,
                            Properties = new Dictionary<string, Schema>
                            {
                                ["ja"] = new Schema { Type = Google.GenAI.Types.Type.String, Description = "日本語の用語" },
                                ["target"] = new Schema { Type = Google.GenAI.Types.Type.String, Description = "適用した訳語" }
                            },
                            Required = new List<string> { "ja", "target" }
                        }
                    },
                    ["flagged_issues"] = new Schema { Type = Google.GenAI.Types.Type.String, Description = "翻訳上の問題や懸念点（なければ空文字）" }
                },
                Required = new List<string> { "translated_text", "applied_terms", "flagged_issues" }
            }
        };

        Console.WriteLine("\n翻訳をリクエスト中...");
        
        try
        {
            var response = await client.Models.GenerateContentAsync(
                model: Settings.DefaultModel, 
                contents: prompt,
                config: config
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
