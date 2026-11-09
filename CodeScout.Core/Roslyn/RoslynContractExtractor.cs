using System;
using System.Collections.Generic;
using System.Linq;
using CodeScout.Core.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CodeScout.Core.Roslyn
{
    public interface IRoslynContractExtractor
    {
        EndpointContract ExtractFromSourceText(string codeText, string defaultRoute = "/api/endpoint");
        Dictionary<string, PropertyDef> ExtractProperties(string codeText, out string typeName);
    }

    public class RoslynContractExtractor : IRoslynContractExtractor
    {
        public EndpointContract ExtractFromSourceText(string codeText, string defaultRoute = "/api/endpoint")
        {
            var contract = new EndpointContract
            {
                Route = defaultRoute,
                RawCode = codeText
            };

            if (string.IsNullOrWhiteSpace(codeText))
            {
                return contract;
            }

            try
            {
                // In-Memory Syntax Tree Parse (RAM only, 0ms disk overhead)
                SyntaxTree tree = CSharpSyntaxTree.ParseText(codeText);
                CompilationUnitSyntax root = tree.GetCompilationUnitRoot();

                // 1. Look for Controller or Minimal API endpoints
                var methodDecl = root.DescendantNodes().OfType<MethodDeclarationSyntax>().FirstOrDefault();
                var classDecl = root.DescendantNodes().OfType<ClassDeclarationSyntax>().FirstOrDefault();

                if (classDecl != null)
                {
                    contract.ControllerName = classDecl.Identifier.Text;
                    contract.ServiceName = classDecl.Identifier.Text.Replace("Controller", "Service");

                    // Check for class-level [Route("...")]
                    var classRouteAttr = GetAttributeArgument(classDecl.AttributeLists, "Route");
                    if (!string.IsNullOrEmpty(classRouteAttr))
                    {
                        contract.Route = classRouteAttr;
                    }
                }

                if (methodDecl != null)
                {
                    contract.ActionName = methodDecl.Identifier.Text;
                    contract.ReturnType = methodDecl.ReturnType.ToString();

                    // Check HTTP Verb attributes: [HttpGet], [HttpPost], [HttpPut], [HttpDelete]
                    foreach (var attrList in methodDecl.AttributeLists)
                    {
                        foreach (var attr in attrList.Attributes)
                        {
                            var name = attr.Name.ToString();
                            if (name.StartsWith("Http"))
                            {
                                contract.HttpMethod = name.Replace("Http", "").ToUpperInvariant();

                                // Extract inline route if present: [HttpGet("orders/{id}")]
                                if (attr.ArgumentList != null && attr.ArgumentList.Arguments.Count > 0)
                                {
                                    var routeArg = attr.ArgumentList.Arguments[0].ToString().Trim('"', ' ');
                                    if (!string.IsNullOrEmpty(routeArg))
                                    {
                                        contract.Route = routeArg.StartsWith("/") ? routeArg : "/" + routeArg;
                                    }
                                }
                            }
                        }
                    }

                    // Extract Method Parameters
                    foreach (var param in methodDecl.ParameterList.Parameters)
                    {
                        var paramName = param.Identifier.Text;
                        var paramType = param.Type?.ToString() ?? "object";
                        var isOptional = param.Default != null || paramType.EndsWith("?");
                        var line = param.GetLocation().GetLineSpan().StartLinePosition.Line + 1;

                        var source = "FromQuery";
                        if (param.AttributeLists.Any(al => al.Attributes.Any(a => a.Name.ToString().Contains("FromBody"))))
                            source = "FromBody";
                        else if (param.AttributeLists.Any(al => al.Attributes.Any(a => a.Name.ToString().Contains("FromRoute"))))
                            source = "FromRoute";
                        else if (contract.Route.Contains("{" + paramName + "}"))
                            source = "FromRoute";

                        contract.Parameters[paramName] = new ParameterDef
                        {
                            Name = paramName,
                            Type = paramType.TrimEnd('?'),
                            Source = source,
                            IsOptional = isOptional,
                            LineNumber = line
                        };
                    }
                }

                // 2. Extract DTO Properties (Models, Records, Classes)
                var props = ExtractProperties(codeText, out string typeName);
                contract.Properties = props;
                contract.DtoName = typeName;
            }
            catch
            {
                // Graceful fallback for incomplete keystroke tokens
            }

            return contract;
        }

        public Dictionary<string, PropertyDef> ExtractProperties(string codeText, out string typeName)
        {
            var properties = new Dictionary<string, PropertyDef>(StringComparer.OrdinalIgnoreCase);
            typeName = "UnknownModel";

            if (string.IsNullOrWhiteSpace(codeText))
                return properties;

            try
            {
                SyntaxTree tree = CSharpSyntaxTree.ParseText(codeText);
                CompilationUnitSyntax root = tree.GetCompilationUnitRoot();

                // Find type declaration (class or record)
                var typeDecl = root.DescendantNodes().OfType<TypeDeclarationSyntax>().FirstOrDefault();
                if (typeDecl != null)
                {
                    typeName = typeDecl.Identifier.Text;
                    var propDecls = typeDecl.Members.OfType<PropertyDeclarationSyntax>();
                    foreach (var prop in propDecls)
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
                    ExtractFallbackProperties(codeText, properties, ref typeName);
                }
            }
            catch
            {
                ExtractFallbackProperties(codeText, properties, ref typeName);
            }

            return properties;
        }

        private static string? GetAttributeArgument(SyntaxList<AttributeListSyntax> attributeLists, string attributeName)
        {
            foreach (var list in attributeLists)
            {
                foreach (var attr in list.Attributes)
                {
                    if (attr.Name.ToString().Equals(attributeName, StringComparison.OrdinalIgnoreCase))
                    {
                        if (attr.ArgumentList != null && attr.ArgumentList.Arguments.Count > 0)
                        {
                            return attr.ArgumentList.Arguments[0].ToString().Trim('"', ' ');
                        }
                    }
                }
            }
            return null;
        }

        private static void ExtractFallbackProperties(string codeText, Dictionary<string, PropertyDef> properties, ref string typeName)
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
                            typeName = parts[p + 1].Trim('{', ':', ' ');
                            break;
                        }
                    }
                }
                else if (line.Contains("public ") && line.Contains("{") && line.Contains("get;"))
                {
                    var tokens = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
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
