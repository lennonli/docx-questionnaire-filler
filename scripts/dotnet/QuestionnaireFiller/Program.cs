using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

// Usage: QuestionnaireFiller --input <questionnaire.docx> --output <filled.docx> --mapping <mapping.json> [--transcript <transcript.json>]

var args = Environment.GetCommandLineArgs();
string inputPath = null, outputPath = null, mappingPath = null, transcriptPath = null;

for (int i = 1; i < args.Length - 1; i++)
{
    if (args[i] == "--input" && i + 1 < args.Length) inputPath = args[++i];
    else if (args[i] == "--output" && i + 1 < args.Length) outputPath = args[++i];
    else if (args[i] == "--mapping" && i + 1 < args.Length) mappingPath = args[++i];
    else if (args[i] == "--transcript" && i + 1 < args.Length) transcriptPath = args[++i];
}

if (string.IsNullOrEmpty(inputPath) || string.IsNullOrEmpty(outputPath) || string.IsNullOrEmpty(mappingPath))
{
    Console.WriteLine("Usage: QuestionnaireFiller --input <docx> --output <docx> --mapping <json> [--transcript <json>]");
    Environment.Exit(1);
}

// Load mapping
var mappingJson = File.ReadAllText(mappingPath);
var mapping = JsonSerializer.Deserialize<QAMapping>(mappingJson);

// Load transcript if provided
Dictionary<string, string> transcriptReplies = new();
if (!string.IsNullOrEmpty(transcriptPath) && File.Exists(transcriptPath))
{
    var transcriptJson = File.ReadAllText(transcriptPath);
    transcriptReplies = JsonSerializer.Deserialize<Dictionary<string, string>>(transcriptJson) ?? new();
}

Console.WriteLine($"Opening document: {inputPath}");
File.Copy(inputPath, outputPath, true);

using (var doc = WordprocessingDocument.Open(outputPath, true))
{
    var body = doc.MainDocumentPart.Document.Body;
    var paragraphs = body.Elements<Paragraph>().ToList();
    
    Console.WriteLine($"Total paragraphs: {paragraphs.Count}");
    
    int updatedCount = 0;
    int insertedCount = 0;
    
    // Separate operations into updates and inserts
    List<(int index, string text)> inserts = new();
    List<(int index, string text)> updates = new();
    
    foreach (var qa in mapping.Questions)
    {
        string replyText = null;
        
        // Get reply from mapping or transcript
        if (mapping.Replies != null && mapping.Replies.ContainsKey(qa.Id))
        {
            var reply = mapping.Replies[qa.Id];
            if (reply is string s)
                replyText = s;
            else if (reply is JsonElement arr && arr.ValueKind == JsonValueKind.Array)
            {
                replyText = string.Join("\n", arr.EnumerateArray().Select(e => e.GetString()));
            }
        }
        else if (transcriptReplies.TryGetValue(qa.Id, out var trReply))
        {
            replyText = trReply;
        }
        
        if (string.IsNullOrEmpty(replyText))
        {
            Console.WriteLine($"  WARNING: No reply found for {qa.Id}");
            continue;
        }
        
        if (qa.ReplyExists)
        {
            // Update existing reply paragraph(s)
            if (qa.ReplyIndices != null && qa.ReplyIndices.Length > 0)
            {
                foreach (var idx in qa.ReplyIndices)
                {
                    if (idx < paragraphs.Count)
                    {
                        var para = paragraphs[idx];
                        var currentText = GetParagraphText(para).Trim();
                        
                        if (currentText.StartsWith("回复："))
                            continue;
                        
                        ReplaceParagraphText(para, replyText);
                        updatedCount++;
                        Console.WriteLine($"  [{idx}] Updated {qa.Id}");
                    }
                }
            }
        }
        else
        {
            // Insert new reply after question
            if (qa.QuestionIndex >= 0 && qa.QuestionIndex < paragraphs.Count)
            {
                inserts.Add((qa.QuestionIndex + 1, replyText));
                Console.WriteLine($"  [INSERT after {qa.QuestionIndex}] {qa.Id}");
            }
        }
    }
    
    // Execute inserts in REVERSE order to maintain index stability
    inserts.Sort((a, b) => b.index.CompareTo(a.index));
    foreach (var insert in inserts)
    {
        int questionIdx = insert.index - 1;
        if (questionIdx >= 0 && questionIdx < paragraphs.Count)
        {
            var questionPara = paragraphs[questionIdx];
            var newPara = new Paragraph();
            ReplaceParagraphText(newPara, insert.text);
            questionPara.InsertAfterSelf(newPara);
            insertedCount++;
        }
    }
    
    Console.WriteLine($"\nUpdated: {updatedCount}, Inserted: {insertedCount}");
    Console.WriteLine("Document updated successfully.");
}

static string GetParagraphText(Paragraph para)
{
    var texts = para.Descendants<Text>().ToList();
    return string.Join("", texts.Select(t => t.Text));
}

static void ReplaceParagraphText(Paragraph para, string newText)
{
    var runs = para.Elements<Run>().ToList();
    foreach (var run in runs)
    {
        run.Remove();
    }
    
    var lines = newText.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);
    
    for (int i = 0; i < lines.Length; i++)
    {
        var run = new Run();
        var text = new Text(lines[i]) { Space = SpaceProcessingModeValues.Preserve };
        run.Append(text);
        para.Append(run);
        
        if (i < lines.Length - 1)
        {
            para.Append(new Run(new Break()));
        }
    }
}

public class QAMapping
{
    public Question[] Questions { get; set; }
    public JsonElement Replies { get; set; }
}

public class Question
{
    public string Id { get; set; }
    public int QuestionIndex { get; set; }
    public bool ReplyExists { get; set; }
    public int[] ReplyIndices { get; set; }
}
