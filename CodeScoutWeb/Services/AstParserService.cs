using System;
using System.Collections.Generic;
using System.Linq;
using CodeScoutWeb.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CodeScoutWeb.Services
{
    public interface IAstParserService
    {
        Dictionary<string, PropertyDef> ExtractProperties(string codeText, out string className);
    }

    public class AstParserService : IAstParserService
    {
        public Dictionary<string, PropertyDef> ExtractProperties(string codeText, out string className)
        {
            var properties = new Dictionary<string, PropertyDef>(StringComparer.OrdinalIgnoreCase);
            className = "UnknownDto";

            if (string.IsNullOrWhiteSpace(codeText))
            {
                return properties;
            }

            try
            {
                // Parse code text into Roslyn Syntax Tree in volatile RAM (Zero-Code-Retention)
                SyntaxTree tree = CSharpSyntaxTree.ParseText(codeText);
                CompilationUnitSyntax root = tree.GetCompilationUnitRoot();

                // Find the first class or record definition
                var classDecl = root.DescendantNodes().OfType<TypeDeclarationSyntax>().FirstOrDefault();
                if (classDecl != null)
                {
                    className = classDecl.Identifier.Text;

                    // Extract all public properties
                    var propDeclarations = classDecl.Members.OfType<PropertyDeclarationSyntax>();
                    foreach (var prop in propDeclarations)
                    {
                        var propName = prop.Identifier.Text;
                        var propType = prop.Type.ToString();
                        bool isNullable = propType.EndsWith("?") || prop.Type is NullableTypeSyntax;
                        var line = prop.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

                        properties[propName] = new PropertyDef
                        {
                            Name = propName,
                            Type = propType.TrimEnd('?'),
                            IsNullable = isNullable,
                            LineNumber = line
                        };
                    }
                }
                else
                {
                    // Fallback scanner for partial text or simple C# lines
                    ExtractFallbackProperties(codeText, properties, ref className);
                }
            }
            catch
            {
                ExtractFallbackProperties(codeText, properties, ref className);
            }

            return properties;
        }

        private void ExtractFallbackProperties(string codeText, Dictionary<string, PropertyDef> properties, ref string className)
        {
            var lines = codeText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Contains("class ") || line.Contains("record "))
                {
                    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    for (int p = 0; p < parts.Length - 1; p++)
                    {
                        if (parts[p] == "class" || parts[p] == "record")
                        {
                            className = parts[p + 1].Trim('{', ':', ' ');
                            break;
                        }
                    }
                }
                else if (line.Contains("public ") && line.Contains("{") && line.Contains("get;"))
                {
                    var tokens = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    // e.g., "public decimal Amount { get; set; }"
                    if (tokens.Length >= 3 && tokens[0] == "public")
                    {
                        var type = tokens[1].TrimEnd('?');
                        var name = tokens[2].Trim('{', ';', ' ');
                        properties[name] = new PropertyDef
                        {
                            Name = name,
                            Type = type,
                            IsNullable = tokens[1].EndsWith("?"),
                            LineNumber = i + 1
                        };
                    }
                }
            }
        }
    }
}
