using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;

/*
Он может быть "координатором анализа", который:

Принимает CodeAnalysisContext

Применяет все ISyntaxRule и накапливает AnalysisFindings

Применяет IFixProvider, получая FixedCode

Применяет IDescriptionProvider, собирая Description

Возвращает CodeAnalysisResult
*/

namespace TrayBot
{
    public class AnalyzerEngine
    {
        private static readonly IFixProvider fixProvider = new CodeFixer();
        private static readonly IDescriptionProvider descriptionProvider = new DescriptionCreater();

        public static CodeAnalysisResult Analyze(string code, SyntaxTree tree, SemanticModel semanticModel)
        {
            var context = new CodeAnalysisContext(code, tree, semanticModel);
            var result = new CodeAnalysisResult(null, new List<string>(), "Результаты анализа");

            // 1. Синтаксический анализ
            foreach (var rule in Rules.AllRules)
            {
                rule.AnalyzeRule(result, semanticModel, tree);
            }

            // 2. Чиним код
            var root = tree.GetRoot();
            var fixedCode = fixProvider.ApplyFixes(root, semanticModel);
            result.FixedCode = fixedCode;

            // 3. Генерируем описание
            result.Description = descriptionProvider.CreateDescription(result);

            return result;
        }
    }
}
