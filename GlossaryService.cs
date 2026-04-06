using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NMeCab.Specialized; // LibNMeCab.IpaDicBin の名前空間
using Ganss.Text; // Aho-Corasick の名前空間

public static class GlossaryService
{
    /// <summary>
    /// 用語集ファイルから、テキストに含まれる用語を動的に抽出します。
    /// </summary>
    public static async Task<Dictionary<string, string>> ExtractTermsAsync(string textToTranslate, string glossaryFilePath)
    {
        // 用語集を読み込む
        var fullGlossary = new Dictionary<string, string>();
        try
        {
            string[] lines = await System.IO.File.ReadAllLinesAsync(glossaryFilePath);
            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("【"))
                {
                    continue;
                }
                string[] parts = line.Split(new[] { "->" }, StringSplitOptions.None);
                if (parts.Length == 2)
                {
                    string key = parts[0].Trim();
                    string value = parts[1].Trim();
                    fullGlossary[key] = value;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n[Error] {glossaryFilePath} の読み込みに失敗しました: {ex.Message}");
            throw;
        }
        
        // 1. 形態素解析による境界インデックスの取得
        var boundaryPoints = new HashSet<int> { 0 };
        try
        {
            using (var tagger = MeCabIpaDicTagger.Create())
            {
                var nodes = tagger.Parse(textToTranslate);
                int currentOffset = 0;
                foreach (var node in nodes)
                {
                    if (!string.IsNullOrEmpty(node.Surface))
                    {
                        int index = textToTranslate.IndexOf(node.Surface, currentOffset);
                        if (index >= 0)
                        {
                            boundaryPoints.Add(index);
                            currentOffset = index + node.Surface.Length;
                            boundaryPoints.Add(currentOffset);
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("MeCabによる形態素解析に失敗したため、用語の抽出を中断します。", ex);
        }
        
        // 2. Aho-Corasick によるスキャンと境界検証
        var extractedGlossary = new Dictionary<string, string>();
        
        var acKeys = fullGlossary.Keys.ToArray();
        var ac = new AhoCorasick(acKeys);
        var results = ac.Search(textToTranslate);
        
        var sortedResults = results.OrderByDescending(r => r.Word.Length);
        var acceptedSpans = new List<(int Start, int End)>();
        
        foreach (var match in sortedResults)
        {
            int matchStart = match.Index;
            int matchEnd = match.Index + match.Word.Length;
            
            if (boundaryPoints.Contains(matchStart) && boundaryPoints.Contains(matchEnd))
            {
                bool covered = false;
                foreach (var span in acceptedSpans)
                {
                    if (matchStart >= span.Start && matchEnd <= span.End)
                    {
                        covered = true;
                        break;
                    }
                }
                
                if (!covered)
                {
                    extractedGlossary[match.Word] = fullGlossary[match.Word];
                    acceptedSpans.Add((matchStart, matchEnd));
                }
            }
        }
        
        return extractedGlossary;
    }
}
