using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Google.GenAI;
using Google.GenAI.Types;

public static class ModelComparison
{
    public static async Task RunAsync(string textFilePath, string glossaryFilePath)
    {
        Console.WriteLine("--- モデル比較 ＆ AI自動評価 ---");
        
        var client = new Client();
        
        // 翻訳対象のテキストを読み込む
        string textToTranslate = await System.IO.File.ReadAllTextAsync(textFilePath);
        Console.WriteLine($"元の文章: {textToTranslate}");
        
        // GlossaryService の共通メソッドを呼び出して用語を抽出
        Console.WriteLine("[情報] GlossaryService を使用して用語を抽出します...");
        var extractedGlossary = await GlossaryService.ExtractTermsAsync(textToTranslate, glossaryFilePath);
        
        Console.WriteLine($"抽出された用語数: {extractedGlossary.Count}");
        foreach (var kvp in extractedGlossary)
        {
            Console.WriteLine($"  - {kvp.Key} -> {kvp.Value}");
        }
        
        // プロンプトの組み立て
        string glossaryPromptText = "";
        foreach (var kvp in extractedGlossary)
        {
            glossaryPromptText += $"- {kvp.Key} -> {kvp.Value}\n";
        }
        
        string systemInstruction = """
        あなたはプロのゲーム翻訳者です。
        与えられた日本語のゲームテキストを、提供された用語集に従って英語に翻訳してください。

        【厳守事項】
        1. 用語集に指定されている単語は、たとえ一般的でない訳（例: 剣 ＝ Iron Stick）であっても、必ず指定された通りに翻訳してください。
        2. 出力する文章は、指定された用語を除き、すべて自然な英語で記述してください。入力が日本語であっても、出力に日本語をそのまま残してはいけません。100%英語で出力してください。

        また、翻訳結果に加えて、どの用語を適用したかを applied_terms に記録し、翻訳に関して問題や注意点があれば flagged_issues に記載してください（なければ空文字）。
        """;

        string prompt = $$"""
        【用語集】
        {{glossaryPromptText}}

        【テキスト】
        {{textToTranslate}}
        """;
        
        // 4. 3つのモデルで翻訳実行
        string[] models = new string[] {
            Settings.DefaultModel,
            "gemini-2.5-flash",
            Settings.JudgeModel
        };
        
        var translationResults = new Dictionary<string, string>();
        
        foreach (var model in models)
        {
            Console.WriteLine($"\n[モデル: {model}] 翻訳リクエスト中...");
            try
            {
                var response = await client.Models.GenerateContentAsync(
                    model: model, 
                    contents: prompt,
                    config: new GenerateContentConfig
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
                                    Items = new Schema { Type = Google.GenAI.Types.Type.String },
                                    Description = "適用した用語集の用語一覧"
                                },
                                ["flagged_issues"] = new Schema { Type = Google.GenAI.Types.Type.String, Description = "翻訳上の問題点や注意点（なければ空文字）" }
                            },
                            Required = new List<string> { "translated_text", "applied_terms", "flagged_issues" }
                        }
                    }
                );
                
                if (string.IsNullOrEmpty(response.Text))
                {
                    translationResults[model] = "エラー: モデルから有効なテキスト応答が得られませんでした（フィルタリングされた可能性があります）。";
                    Console.WriteLine($"[警告]: {model} からの応答が空です。");
                }
                else
                {
                    translationResults[model] = response.Text;
                    Console.WriteLine($"[結果]: {response.Text}");
                }
                
                CostCalculator.PrintCostSummary(response, model);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[エラー] {model} でのエラー: {ex.Message}");
                translationResults[model] = $"エラー: {ex.Message}";
            }
        }
        
        // 5. 審判（Judge）による評価
        Console.WriteLine("\n[審判] AIによる自動評価をリクエスト中...");
        
        string judgePrompt = $"""
        あなたはプロのゲーム翻訳家です。以下の日本語のゲームテキストに対する、3つの英語翻訳結果を評価してください。
        各モデルは「特殊な固有名詞（例: 剣 ＝ Iron Stick）」を使うよう指示されています。

        【評価基準】
        1. **用語の正確な適用**: 指定された特殊な訳語が漏れなく使われているか（例: 勇者 ＝ Destined One, 剣 ＝ Iron Stick）。
        2. **文脈の自然さ**: 特殊な単語を使っているにもかかわらず、英語として不自然さが少なく、RPGのテキストとして雰囲気が出ているか。

        【元のテキスト】
        {textToTranslate}

        【評価対象（JSON形式の生出力）】
        - 翻訳A (Flash Lite): {translationResults["gemini-2.5-flash-lite"]}
        - 翻訳B (Flash): {translationResults["gemini-2.5-flash"]}
        - 翻訳C (Pro): {translationResults["gemini-2.5-pro"]}

        各出力の「優れている点」「劣っている点」を分析し、**どれが最も優れているか（1位〜3位）**とその理由を日本語で判定してください。
        """;
        
        try
        {
            var judgeResponse = await client.Models.GenerateContentAsync(
                model: Settings.JudgeModel,
                contents: judgePrompt
            );
            
            Console.WriteLine("\n=== AI自動評価結果 ===");
            Console.WriteLine(judgeResponse.Text);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n[エラー] 審判役（Pro）の呼び出しに失敗しました: {ex.Message}");
        }
    }
}
