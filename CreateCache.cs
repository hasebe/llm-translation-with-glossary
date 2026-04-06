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
