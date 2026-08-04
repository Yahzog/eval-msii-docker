using System.Text.RegularExpressions;

namespace TpApi;

/// <summary>
/// Petite regle metier, presente surtout pour donner matiere au test unitaire de la CI.
/// </summary>
public static class TitreUtils
{
    public static string Normaliser(string? titre)
    {
        if (string.IsNullOrWhiteSpace(titre))
        {
            throw new ArgumentException("Le titre ne peut pas etre vide", nameof(titre));
        }

        return Regex.Replace(titre.Trim(), @"\s+", " ");
    }
}
