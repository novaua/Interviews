using System.Text.Encodings.Web;
using System.Text.Json;

namespace DupLines.Reporting;

/// <summary>
/// Отчёт в SARIF 2.1.0 (OASIS Static Analysis Results Interchange Format).
/// Каждый класс клонов — один result со списком locations: SARIF допускает
/// несколько локаций у одной находки именно в случае, когда исправить проблему
/// можно только правкой во всех местах сразу, а копипаста — ровно такой случай.
/// </summary>
public sealed class SarifReportWriter : IReportWriter
{
    private const string RuleId = "DUP001";
    private const int MaxLocationsPerResult = 64;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public void Write(TextWriter output, Report report)
    {
        SourceDocument doc = report.Document;
        string artifactUri = ToArtifactUri(doc.Path);

        var results = new List<object>(report.Classes.Count);

        foreach (CloneClass clone in report.Classes)
        {
            var locations = new List<object>();
            int emitted = 0;

            foreach (int start in clone.Starts)
            {
                if (emitted >= MaxLocationsPerResult) break;

                var region = new Dictionary<string, object?>
                {
                    ["startLine"] = start + 1,
                    ["startColumn"] = 1,
                    ["endLine"] = start + clone.Length
                };

                // Сниппет прикладываем только к первому вхождению: содержимое одно и то же,
                // а размер файла отчёта иначе растёт кратно числу копий.
                if (emitted == 0)
                {
                    region["snippet"] = new Dictionary<string, object?>
                    {
                        ["text"] = string.Join('\n', clone.BlockLines(doc))
                    };
                }

                locations.Add(new Dictionary<string, object?>
                {
                    ["physicalLocation"] = new Dictionary<string, object?>
                    {
                        ["artifactLocation"] = new Dictionary<string, object?>
                        {
                            ["uri"] = artifactUri,
                            ["index"] = 0
                        },
                        ["region"] = region
                    }
                });

                emitted++;
            }

            results.Add(new Dictionary<string, object?>
            {
                ["ruleId"] = RuleId,
                ["ruleIndex"] = 0,
                ["level"] = "warning",
                ["message"] = new Dictionary<string, object?>
                {
                    ["text"] = BuildMessage(clone, doc)
                },
                ["locations"] = locations,
                ["partialFingerprints"] = new Dictionary<string, object?>
                {
                    ["duplicatedBlock/v1"] = clone.Fingerprint(doc)
                },
                ["properties"] = new Dictionary<string, object?>
                {
                    ["blockLines"] = clone.Length,
                    ["occurrences"] = clone.Occurrences,
                    ["redundantLines"] = clone.RedundantLines
                }
            });
        }

        var sarif = new Dictionary<string, object?>
        {
            ["$schema"] = "https://json.schemastore.org/sarif-2.1.0.json",
            ["version"] = "2.1.0",
            ["runs"] = new object[]
            {
                new Dictionary<string, object?>
                {
                    ["tool"] = new Dictionary<string, object?>
                    {
                        ["driver"] = new Dictionary<string, object?>
                        {
                            ["name"] = Report.ToolName,
                            ["version"] = Report.ToolVersion,
                            ["informationUri"] = "https://example.invalid/duplines",
                            ["rules"] = new object[]
                            {
                                new Dictionary<string, object?>
                                {
                                    ["id"] = RuleId,
                                    ["name"] = "DuplicatedLineBlock",
                                    ["shortDescription"] = new Dictionary<string, object?>
                                    {
                                        ["text"] = "Duplicated block of source lines."
                                    },
                                    ["fullDescription"] = new Dictionary<string, object?>
                                    {
                                        ["text"] = "A maximal block of consecutive lines occurs more than " +
                                                   "once in the file byte-for-byte after trailing-whitespace " +
                                                   "normalization (a type-1 clone)."
                                    },
                                    ["help"] = new Dictionary<string, object?>
                                    {
                                        ["text"] = "Extract the repeated block into a shared function, " +
                                                   "constant or template."
                                    },
                                    ["defaultConfiguration"] = new Dictionary<string, object?>
                                    {
                                        ["level"] = "warning"
                                    },
                                    ["properties"] = new Dictionary<string, object?>
                                    {
                                        ["tags"] = new[] { "maintainability", "duplication" }
                                    }
                                }
                            }
                        }
                    },
                    ["artifacts"] = new object[]
                    {
                        new Dictionary<string, object?>
                        {
                            ["location"] = new Dictionary<string, object?> { ["uri"] = artifactUri },
                            ["length"] = doc.LineCount,
                            ["sourceLanguage"] = LanguageOf(doc.Path)
                        }
                    },
                    ["invocations"] = new object[]
                    {
                        new Dictionary<string, object?>
                        {
                            ["executionSuccessful"] = true,
                            ["endTimeUtc"] = DateTime.UtcNow.ToString("O")
                        }
                    },
                    ["results"] = results,
                    ["columnKind"] = "utf16CodeUnits",
                    ["properties"] = new Dictionary<string, object?>
                    {
                        ["minBlockLines"] = report.Options.MinLines,
                        ["totalLines"] = doc.LineCount,
                        ["duplicatedLines"] = report.DuplicatedLines,
                        ["duplicationRatio"] = Math.Round(report.DuplicationRatio, 4)
                    }
                }
            }
        };

        output.Write(JsonSerializer.Serialize(sarif, JsonOptions));
        output.WriteLine();
    }

    private static string BuildMessage(CloneClass clone, SourceDocument doc)
    {
        IEnumerable<string> ranges = clone.Starts
            .Take(5)
            .Select(s => $"{s + 1}-{s + clone.Length}");

        string list = string.Join(", ", ranges);
        if (clone.Occurrences > 5) list += ", …";

        return $"Block of {clone.Length} lines is duplicated {clone.Occurrences} times " +
               $"(lines {list}); {clone.RedundantLines} redundant lines.";
    }

    /// <summary>Относительный путь с прямыми слэшами — то, что ожидает GitHub Code Scanning.</summary>
    private static string ToArtifactUri(string path)
    {
        string full = Path.GetFullPath(path);
        string relative = Path.GetRelativePath(Directory.GetCurrentDirectory(), full);

        if (relative.StartsWith("..", StringComparison.Ordinal))
            return new Uri(full).AbsoluteUri;

        return relative.Replace('\\', '/');
    }

    private static string? LanguageOf(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".cs" => "csharp",
        ".ts" or ".tsx" => "typescript",
        ".js" or ".jsx" => "javascript",
        ".dart" => "dart",
        ".py" => "python",
        ".sql" => "sql",
        ".xml" or ".csproj" or ".props" => "xml",
        ".json" => "json",
        ".yml" or ".yaml" => "yaml",
        _ => null
    };
}
