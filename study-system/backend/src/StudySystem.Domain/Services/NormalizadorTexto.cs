using System.Globalization;
using System.Text;

namespace StudySystem.Domain.Services;

/// <summary>
/// Normalização usada APENAS para comparação/busca (PD-027).
/// O texto original nunca é sobrescrito.
/// Regras: minúsculas, sem acentos, espaços colapsados e trim.
/// </summary>
public static class NormalizadorTexto
{
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return string.Empty;

        var decomposto = texto.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposto.Length);
        var ultimoEspaco = false;

        foreach (var c in decomposto)
        {
            var categoria = CharUnicodeInfo.GetUnicodeCategory(c);
            if (categoria == UnicodeCategory.NonSpacingMark) continue;

            if (char.IsWhiteSpace(c))
            {
                if (!ultimoEspaco) sb.Append(' ');
                ultimoEspaco = true;
                continue;
            }

            sb.Append(char.ToLowerInvariant(c));
            ultimoEspaco = false;
        }

        return sb.ToString().Trim();
    }
}
