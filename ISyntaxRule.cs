using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static TrayBot.Rules.ParameterMismatchRule;

/*
Сравнение количества параметров и аргументов.

Сравнение типов аргументов.

Выявление override-методов.

Использование try/catch.
*/

namespace TrayBot
{
    public interface ISyntaxRule
    {
        void AnalyzeRule(CodeAnalysisResult result, SemanticModel semanticModel, SyntaxTree tree);
    }

    public class Rules
    {
        public void ConstructorCodeAnalysisResult(string fixedCode, List<string> errors, string description)
        {
            List<string> analysisFindings = new List<string>();
            var result = new CodeAnalysisResult(fixedCode, errors, description);
            result.AnalysisFindings = new List<string>();
        }

        public static readonly ISyntaxRule[] AllRules = new ISyntaxRule[] { new ParameterMismatchRule(), new NodeDeclarationRule() };

        // Сравнение колличества аргументов и параметров символа
        public class ParameterMismatchRule : ISyntaxRule
        {
            public void AnalyzeRule(CodeAnalysisResult result, SemanticModel semanticModel, SyntaxTree tree)
            {
                var root = tree.GetRoot();

                // Берем все синтаксические ноды в дереве
                // Фильтруем конструкции OfType<InvocationExpressionSyntax> вызова: example - Console.WriteLine("ok");
                // invokedMethod - один конкретный вызов метода
                foreach (var invokedMethod in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
                {
                    var symbolInfo = semanticModel.GetSymbolInfo(invokedMethod);

                    IMethodSymbol invokedSymbol = null;

                    if (symbolInfo.Symbol != null)
                    {
                        invokedSymbol = symbolInfo.Symbol as IMethodSymbol;
                    }

                    else if (symbolInfo.CandidateSymbols.Length == 1 && symbolInfo.CandidateSymbols[0] is IMethodSymbol candidate)
                    {
                        invokedSymbol = candidate;
                    }

                    else if (symbolInfo.CandidateSymbols.Length > 1)
                    {
                        // Мы берем в методе список аргументов: example - ("ok", 42)
                        // Проходим по каждому аргументу и берем его семантический тип
                        // Некоторые выражения могут возвращать как Type значения null для этого мы дальше проверяем t != null
                        // ToArray - фиксируем результаты в массив
                        var argTypes = invokedMethod.ArgumentList.Arguments
                            .Select(a => semanticModel.GetTypeInfo(a.Expression).Type)
                            .ToArray();

                        // Из набора перегрузок оставляем только методы
                        // Берём первую перегрузку
                        // Проверяем равно ли колличество параметров числу фактических аргументов
                        // Связываем (Zip) каждый параметр p с типом аргумента t по позиции
                        // SymbolEqualityComparer.Default.Equals(p.Type, t) тип параметра точно равен типу аргумента
                        invokedSymbol = symbolInfo.CandidateSymbols
                            .OfType<IMethodSymbol>()
                            .FirstOrDefault(m => m.Parameters.Length == argTypes.Length &&
                            m.Parameters.Zip(argTypes, (p, t) =>
                            t != null && t.IsSameOrDerivedFrom(p.Type))
                            .All(eq => eq));
                    }

                    // Если символ был определен проверка продолжается
                    if (invokedSymbol != null)
                    {
                        var parameters = invokedSymbol.Parameters.Length;
                        var invokedArguments = invokedMethod.ArgumentList.Arguments.Count;

                        if (invokedArguments != parameters)
                        {
                            result.Errors.Add($"Количество аргументов ({invokedArguments}) не совпадает с количеством параметров ({parameters}) в методе {invokedSymbol.Name}\n");
                        }

                        else
                        {
                            for (var i = 0; i < parameters; i++)
                            {
                                var nodetype = semanticModel.GetTypeInfo(invokedMethod.ArgumentList.Arguments[i]);
                                if (SymbolEqualityComparer.Default.Equals(nodetype.Type, invokedSymbol.Parameters[i].Type))
                                {
                                    var invokedName = invokedSymbol.Parameters[i].Name;
                                    var invokedType = invokedSymbol.Parameters[i].Type;
                                    var invokedFactType = nodetype.Type.ToDisplayString();

                                    result.AnalysisFindings.Add($"OK: В параметре ({invokedName}) его тип ({invokedType}) совпадает с фактическим - ({invokedFactType})\n");
                                }
                            }
                        }
                    }
                }
            }
        }
        public class NodeDeclarationRule : ISyntaxRule
        {
            // Проверка на class, method, try catch
            public void AnalyzeRule(CodeAnalysisResult result, SemanticModel semanticModel, SyntaxTree tree)
            {
                var root = tree.GetRoot();
                var classesSyntax = root.DescendantNodes().OfType<ClassDeclarationSyntax>();
                var methodsSyntax = root.DescendantNodes().OfType<MethodDeclarationSyntax>();
                var tryStatementsSyntax = root.DescendantNodes().OfType<TryStatementSyntax>();

                foreach (var tryStatement in tryStatementsSyntax)
                {
                    foreach (var catchClause in tryStatement.Catches)
                    {
                        // Проверка типа исключения
                        if (catchClause.Declaration == null)
                        {
                            result.Errors.Add("Обнаружен catch без указания типа исключения.");
                        }
                        else
                        {
                            var exceptionType = catchClause.Declaration.Type.ToString();
                            result.AnalysisFindings.Add($"Catch перехватывает исключение типа {exceptionType}");

                            // Проверка, что ловим именно System.Exception (или его наследников)
                            var baseType = semanticModel.Compilation.GetTypeByMetadataName("System.Exception");
                            var typeInfo = semanticModel.GetTypeInfo(catchClause.Declaration.Type);
                            if (typeInfo.Type != null && !typeInfo.Type.IsSameOrDerivedFrom(baseType))
                            {
                                result.Errors.Add($"Catch ловит не исключение, а {typeInfo.Type}");
                            }
                        }

                        // Проверка, что catch не пустой
                        if (!catchClause.Block.Statements.Any())
                        {
                            result.Errors.Add("Обнаружен пустой catch-блок (ошибки будут проглочены).");
                        }
                    }
                }

                foreach (var invokedMethod in methodsSyntax)
                {
                    var methodSymbol = semanticModel.GetDeclaredSymbol(invokedMethod);
                    if (methodSymbol?.IsOverride == true && methodSymbol.OverriddenMethod == null)
                    {
                        result.Errors.Add($"Метод {methodSymbol.Name} является override но найден базовый метод для переопределени");
                    }

                    foreach (var Classes in root.DescendantNodes().OfType<ClassDeclarationSyntax>())
                    {
                        var classSymbol = semanticModel.GetDeclaredSymbol(Classes);
                        if (classSymbol.IsOverride && classSymbol != null)
                        {
                            result.Errors.Add($"Класс {classSymbol.Name} является override но найден базовый класс для переопределения");
                        }
                    }
                }

                foreach (var classes in classesSyntax)
                {
                    var classSymbol = semanticModel.GetDeclaredSymbol(classes);

                    var containingType = classSymbol.ContainingType; // есть ли наследование

                    if (classSymbol.AllInterfaces.Any())
                    {
                        bool isAbstract = false;
                        bool isSealed = false;
                        bool isStatic = false;
                        bool isOverride = false;

                        if (!SymbolEqualityComparer.Default.Equals(classSymbol.BaseType, containingType))
                        {
                            // Если базовый тип равен типу символа
                            isOverride = true;
                        }

                        if (classSymbol.IsAbstract)
                        {
                            // Если класс абстрактный
                            isAbstract = true;
                        }

                        if (classSymbol.IsSealed)
                        {
                            // Если класс неизменяем
                            isSealed = true;
                        }

                        if (classSymbol.IsStatic)
                        {
                            // Если класс статичен
                            isStatic = true;
                        }

                        result.AnalysisFindings.Add($"В {classSymbol.Name}: наследование: {isOverride} абстрактность: {isAbstract} статичность: {isStatic} неизменяемость: {isSealed}");
                    }
                }
            }
        }
    }
}