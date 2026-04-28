using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;

namespace TrayBot
{
    public static class SymbolExtensions
    {
        public static bool IsSameOrDerivedFrom(this ITypeSymbol type, ITypeSymbol other)
        {
            if (type == null || other == null) return false;

            // Проверка на равенство
            if (SymbolEqualityComparer.Default.Equals(type, other))
                return true;

            // Проверка по цепочке наследования
            for (var t = type.BaseType; t != null; t = t.BaseType)
            {
                if (SymbolEqualityComparer.Default.Equals(t, other))
                    return true;
            }

            return false;
        }
    }
}
