// Erreur de chargement d'une partie : le jeu affiche « Erreur » puis retourne au menu, mais n'écrit l'exception
// dans aucun fichier lisible (logger interne). On la recopie en entier dans le journal BepInEx pour trouver la cause.
using System;

namespace CastleStoryRework.AI
{
    public static class ErreurChargement
    {
        // Préfixe de Architecte.OnLoadError(Exception e) : ne change rien au comportement du jeu.
        public static void OnLoadErrorPrefix(Exception e)
        {
            try
            {
                if (e == null) { Plugin.Log.LogError("[Chargement] erreur de chargement sans exception."); return; }
                // le jeu passe aussi par ici quand le joueur annule le chargement
                if (e.Message == "UserCancel") { Plugin.Log.LogInfo("[Chargement] chargement annulé par le joueur."); return; }
                // ToString() contient déjà les exceptions internes (« ---> ») et leurs piles
                Plugin.Log.LogError("[Chargement] la partie n'a pas pu être chargée, le jeu retourne au menu. Exception : " + e);
            }
            catch { }
        }
    }
}
