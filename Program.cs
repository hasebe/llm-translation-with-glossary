using System;
using System.Threading.Tasks;

Console.WriteLine("=== ゲーム書籍多言語翻訳スクリプト ===");

// コマンドライン引数の解析
var input = args.Length > 0 ? args[0] : null;

if (input == null)
{
    Console.WriteLine("1: アプローチA (明示的なコンテキストキャッシュ版)");
    Console.WriteLine("2: アプローチB (暗黙的なコンテキストキャッシュ版)");
    Console.WriteLine("3: アプローチC (動的抽出 + 形態素解析)");
    Console.WriteLine("4: キャッシュの事前作成");
    Console.WriteLine("5: モデル比較 ＆ AI自動評価");
    Console.Write("実行する処理を選択してください (1/2/3/4/5): ");
    input = Console.ReadLine();
}

string textFilePath = "";
string glossaryFilePath = "";

// 翻訳処理（1, 2, 3, 5）の場合、引数でのファイル指定を必須とする（引数指定モード時）
if (input == "1" || input == "2" || input == "3" || input == "5")
{
    if (args.Length > 0) // 引数でアプローチが指定されている場合
    {
        if (args.Length < 3)
        {
            Console.WriteLine("[Error] 翻訳対象ファイルと用語集ファイルのパスを指定してください。");
            Console.WriteLine("使用法: dotnet run -- <1|2|3|5> <翻訳対象ファイル> <用語集ファイル>");
            return; // エラーにして実行を止める
        }
        textFilePath = args[1];
        glossaryFilePath = args[2];
    }
    else // インタラクティブモードの場合
    {
        Console.Write("翻訳対象ファイルのパスを入力してください (デフォルト: text_to_translate.txt): ");
        var inputLine = Console.ReadLine();
        if (inputLine == null) { Console.WriteLine("[Error] 入力が中断されました。"); return; }
        textFilePath = string.IsNullOrWhiteSpace(inputLine) ? "text_to_translate.txt" : inputLine;

        if (input != "1")
        {
            Console.Write("用語集ファイルのパスを入力してください (デフォルト: glossary.txt): ");
            inputLine = Console.ReadLine();
            if (inputLine == null) { Console.WriteLine("[Error] 入力が中断されました。"); return; }
            glossaryFilePath = string.IsNullOrWhiteSpace(inputLine) ? "glossary.txt" : inputLine;
        }
    }
}
else if (input == "4")
{
    if (args.Length > 0)
    {
        glossaryFilePath = args.Length >= 2 ? args[1] : "glossary.txt";
    }
    else
    {
        Console.Write("用語集ファイルのパスを入力してください (デフォルト: glossary.txt): ");
        var inputLine = Console.ReadLine();
        if (inputLine == null) { Console.WriteLine("[Error] 入力が中断されました。"); return; }
        glossaryFilePath = string.IsNullOrWhiteSpace(inputLine) ? "glossary.txt" : inputLine;
    }
}

// 実行部分
if (input == "1")
{
    string cacheResourceName = "";
    if (args.Length >= 4)
    {
        cacheResourceName = args[3];
    }
    else
    {
        Console.Write("キャッシュ名（ID）を入力してください: ");
        var inputLine = Console.ReadLine();
        if (inputLine == null) { Console.WriteLine("[Error] 入力が中断されました。"); return; }
        if (string.IsNullOrWhiteSpace(inputLine))
        {
            Console.WriteLine("[Error] キャッシュ名は必須です。");
            return;
        }
        cacheResourceName = inputLine;
    }
    Console.WriteLine($"アプローチAを実行します... (Text: {textFilePath}, Cache: {cacheResourceName})");
    await ApproachA.RunAsync(textFilePath, cacheResourceName);
}
else if (input == "2")
{
    Console.WriteLine($"アプローチBを実行します... (Text: {textFilePath}, Glossary: {glossaryFilePath})");
    await ApproachB.RunAsync(textFilePath, glossaryFilePath);
}
else if (input == "3")
{
    Console.WriteLine($"アプローチCを実行します... (Text: {textFilePath}, Glossary: {glossaryFilePath})");
    await ApproachC.RunAsync(textFilePath, glossaryFilePath);
}
else if (input == "4")
{
    Console.WriteLine($"キャッシュの事前作成を実行します... (Glossary: {glossaryFilePath})");
    await CreateCache.RunAsync(glossaryFilePath);
}
else if (input == "5")
{
    Console.WriteLine($"モデル比較 ＆ AI自動評価を実行します... (Text: {textFilePath}, Glossary: {glossaryFilePath})");
    await ModelComparison.RunAsync(textFilePath, glossaryFilePath);
}
else
{
    Console.WriteLine("無効な選択です。");
}
