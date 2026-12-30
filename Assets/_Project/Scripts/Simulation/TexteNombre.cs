namespace CollisionPlaques.Simulation
{
    /// <summary>
    /// Écrit du texte et des nombres dans un tampon de caractères, sans allocation
    /// (virgule décimale française). Le tampon est ensuite passé à TMP_Text.SetCharArray.
    /// </summary>
    public static class TexteNombre
    {
        /// <summary>Copie un texte constant ; renvoie la position après le dernier caractère.</summary>
        public static int EcrireTexte(char[] tampon, int position, string texte)
        {
            for (int i = 0; i < texte.Length; i++) tampon[position++] = texte[i];
            return position;
        }

        /// <summary>
        /// Écrit la valeur arrondie à <paramref name="decimales"/> chiffres (0 à 3), avec une virgule.
        /// Renvoie la position après le dernier caractère.
        /// </summary>
        public static int EcrireNombre(char[] tampon, int position, float valeur, int decimales)
        {
            int facteur = 1;
            for (int i = 0; i < decimales; i++) facteur *= 10;

            long entier = (long)System.Math.Round((double)valeur * facteur, System.MidpointRounding.AwayFromZero);
            if (entier < 0) { tampon[position++] = '-'; entier = -entier; }

            position = EcrireEntier(tampon, position, entier / facteur);
            if (decimales > 0)
            {
                long reste = entier % facteur;
                tampon[position++] = ',';
                for (int d = facteur / 10; d > 0; d /= 10)
                    tampon[position++] = (char)('0' + (reste / d) % 10);
            }
            return position;
        }

        static int EcrireEntier(char[] tampon, int position, long n)
        {
            int debut = position;
            do { tampon[position++] = (char)('0' + n % 10); n /= 10; } while (n > 0);
            // Les chiffres ont été écrits à l'envers : on les remet dans l'ordre.
            for (int a = debut, b = position - 1; a < b; a++, b--)
            {
                char c = tampon[a]; tampon[a] = tampon[b]; tampon[b] = c;
            }
            return position;
        }
    }
}
