// Ouvriers exclus (0.41.2) : point d'extension pour les plugins de contenu. Un plugin y ajoute une condition
// (Func<Labor, bool>) qui renvoie vrai pour un Bricktron qui reste ouvrier aux yeux du jeu mais ne doit pas recevoir
// les travaux automatiques des plugins (brouette de Logistique…). Exemple prévu : le mage bâtisseur de Magique
// (fiche docs/design/mage-batisseur.md, critère 10), pas encore branché.
// 0.43.1 (retour du 20/12/2026 : « en demandant de ne pas bouger à côté d'une brouette, il a foncé dessus ») :
// TientPosition / Indisponible. Un Bricktron en « Tenir sa position » (Labor.Autonomy == AutonomyStatus.HoldingPosition)
// garde le projet d'inactivité (IdleProject) : les plugins le croyaient libre et lui donnaient un ordre de marche de
// source User (DirectOrderProject.AddMoveToGoal), que Labor.SendOrder exécute comme un ordre du joueur. Ce test est à
// part d'EstExclu : un ouvrier qui tient sa position reste ouvrier (outils améliorés, rangement dans la brouette…), il
// ne doit seulement pas être CHOISI pour un travail automatique.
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

        /// <summary>Vrai si le joueur a ordonné à ce Bricktron de tenir sa position (« Tenir sa position »,
        /// <c>AutonomyStatus.HoldingPosition</c>, instance statique du jeu : comparaison par référence, comme le jeu).
        /// Sans allocation.</summary>
        public static bool TientPosition(Labor l)
        {
            if (l == null) return false;
            try { return ReferenceEquals(l.Autonomy, AutonomyStatus.HoldingPosition); }
            catch { return false; }
        }

        /// <summary>À consulter avant de CHOISIR un ouvrier pour un travail automatique d'un plugin (vidage de brouette,
        /// pousseur de wagon…) : exclu par un plugin (<see cref="EstExclu"/>) ou tenant sa position
        /// (<see cref="TientPosition"/>). Un ordre explicite du joueur ne passe pas par ce test.</summary>
        public static bool Indisponible(Labor l)
        {
            return TientPosition(l) || EstExclu(l);
        }
    }
}
