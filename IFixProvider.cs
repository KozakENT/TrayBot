using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// чинилка

namespace TrayBot
{
    public interface IFixProvider
    {
        string ApplyFixes(SyntaxNode root, SemanticModel semanticModel);
    }

    public class CodeFixer : CSharpSyntaxRewriter, IFixProvider
    {
        public string ApplyFixes(SyntaxNode root, SemanticModel semanticModel) {
            // Error fixes
            var rewriter = new CodeRewriter();
            var newRoot = rewriter.Visit(root);

            if (root.ToFullString() != newRoot.ToFullString())
            {
                if (newRoot != null && root.ToFullString() != newRoot.ToFullString())
                    return newRoot.ToFullString();
            }
            return root.ToFullString();
        }
    }
    public class CodeRewriter : CSharpSyntaxRewriter
    {
        public override Microsoft.CodeAnalysis.SyntaxNode VisitIfStatement(IfStatementSyntax node)
        {
            if (!(node.Statement is BlockSyntax))
            {
                var block = SyntaxFactory.Block(node.Statement);
                return node.WithStatement(block);
            }
            return node;
        }
    }
    
}

