// Ouvriers exclus (0.41.2) : point d'extension pour les plugins de contenu. Un plugin y ajoute une condition
// (Func<Labor, bool>) qui renvoie vrai pour un Bricktron qui reste ouvrier aux yeux du jeu mais ne doit pas recevoir
// les travaux automatiques des plugins (brouette de Logistique…). Exemple prévu : le mage bâtisseur de Magique
// (fiche docs/design/mage-batisseur.md, critère 10), pas encore branché.
using System;
using System.Collections.Generic;
using Brix.Game.AI;

namespace CastleStoryRework.AI
{
    public static class Ouvriers
    {
        /// <summary>Conditions d'exclusion : si l'une renvoie vrai, l'ouvrier est laissé de côté par les travaux
        /// automatiques des plugins. Appelées souvent : chaque condition doit être rapide (cache conseillé).</summary>
        public static readonly List<Func<Labor, bool>> Exclus = new List<Func<Labor, bool>>();

        /// <summary>Vrai si une des conditions de <see cref="Exclus"/> écarte cet ouvrier (sans allocation).</summary>
        public static bool EstExclu(Labor l)
        {
            if (l == null) return false;
            for (int i = 0; i < Exclus.Count; i++)
            {
                bool x = false;
                try { x = Exclus[i](l); } catch { }
                if (x) return true;
            }
            return false;
        }
    }
}
