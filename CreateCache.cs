using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Google.GenAI;
using Google.GenAI.Types;

public static class CreateCache
{
    public static async Task RunAsync(string glossaryFilePath)
    {
        Console.WriteLine("--- キャッシュの事前作成 (C#版) ---");
        
        var client = new Client(httpOptions: new HttpOptions { Timeout = 600000 }); // 10分（ミリ秒単位）
        
        // 外部の用語集ファイルを読み込む
        string largeGlossary = "";
        try
        {
            largeGlossary = await System.IO.File.ReadAllTextAsync(glossaryFilePath);
            Console.WriteLine($"[情報] {glossaryFilePath} から用語集を読み込みました。");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n[Error] {glossaryFilePath} の読み込みに失敗しました: {ex.Message}");
            return;
        }

        Console.WriteLine($"Creating Context Cache for {Settings.DefaultModel}...");
        try
        {
            var contentCache = await client.Caches.CreateAsync(
                model: Settings.DefaultModel,
                config: new CreateCachedContentConfig
                {
                    SystemInstruction = new Content
                    {
                        Parts = new List<Part> { new Part { Text = """
                        あなたはプロのゲーム翻訳者です。
                        与えられた日本語のゲームテキストを、提供された用語集に従って英語に翻訳してください。

                        【厳守事項】
                        1. 用語集に指定されている単語は、たとえ一般的でない訳（例: 剣 ＝ Iron Stick）であっても、必ず指定された通りに翻訳してください。
                        2. 出力する文章は、指定された用語を除き、すべて自然な英語で記述してください。入力が日本語であっても、出力に日本語をそのまま残してはいけません。100%英語で出力してください。

                        適用した用語の一覧や、翻訳以外の説明は絶対に出力しないでください。翻訳結果のテキストのみを返してください。
                        """ } }
                    },
                    Contents = new List<Content>
                    {
                        new Content
                        {
                            Role = "user",
                            Parts = new List<Part> { new Part { Text = largeGlossary } }
                        }
                    },
                    Ttl = "3600s" // 1 hour
                }
            );
            
            Console.WriteLine("\n[Success] Cache created!");
            Console.WriteLine($"Cache Name: {contentCache.Name}");
            Console.WriteLine($"Expires At: {contentCache.ExpireTime}");
            Console.WriteLine("\nこのキャッシュ名を ApproachA.cs などに設定して使用してください。");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n[Error] Failed to create cache: {ex.Message}");
        }
    }
}
