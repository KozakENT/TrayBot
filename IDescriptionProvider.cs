using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

// вывод

namespace TrayBot
{
    public interface IDescriptionProvider
    {
        string CreateDescription(CodeAnalysisResult result);
    }
    public class DescriptionCreater : IDescriptionProvider
    {
        public string CreateDescription(CodeAnalysisResult result)
        {
            var sb = new StringBuilder();

            if (result.Errors.Any())
            {
                sb.AppendLine("Ошибки:");
                foreach (var e in result.Errors)
                    sb.AppendLine(" - " + e);
            }

            if (result.AnalysisFindings.Any())
            {
                sb.AppendLine("Анализ:");
                foreach (var f in result.AnalysisFindings)
                    sb.AppendLine(" + " + f);
            }

            return sb.ToString();
        }
    }
}
