using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace TrayBot
{
    public class CodeAnalysisContext
    {
        public string Code { get; }
        public SyntaxTree Tree { get; }
        public SemanticModel SemanticModel { get; }
        public CodeAnalysisContext(string code, SyntaxTree tree, SemanticModel semanticModel)
        {
            Code = code; Tree = tree; SemanticModel = semanticModel;
        }
    }

    public class CodeAnalysisResult
    {
        public string FixedCode { get; set; }
        public List<string> Errors { get; set; }
        public string Description { get; set; }

        public List<string> AnalysisFindings = new List<string>();

        public CodeAnalysisResult(string fixedCode, List<string> errors, string description)
        {
            FixedCode = fixedCode;
            Errors = errors;
            Description = description;
        }
    }
}
