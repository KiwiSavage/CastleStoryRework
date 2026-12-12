// Réparation en multijoueur : l'autre joueur voyait encore les blocs abîmés alors qu'ils étaient réparés chez l'hôte.
//
// Bug du jeu d'origine : les points de vie d'un bloc posé sont synchronisés par le réseau (SyncVar
// PlacedBlockDamageReceiver._currentHP, avec la fonction de rappel currentHpChanged). Cette fonction ne met à jour
// l'aspect du bloc (fissures) que si son drapeau _ready est vrai ; or ce drapeau n'est mis à vrai que PAR le premier
// changement, qui est donc avalé sans mettre l'aspect à jour. Chez le second joueur, un bloc abîmé avant son arrivée
// (ou avant le chargement de la partie) n'a jamais eu de changement : sa réparation complète, d'un seul coup, est
// avalée → il reste fissuré chez lui pour toujours. Chez l'hôte, le premier dégât d'un bloc était avalé de la même façon
// (bloc pas suivi par DamagedBlockTracker, donc pas réparé par la tâche).
//
// Correctif : dès que le bloc est connu (_bd), le drapeau est mis à vrai AVANT la fonction de rappel, qui applique donc
// aussi le premier changement.
using System;
using Brix.Game.AI.Damage;
using HarmonyLib;

namespace CastleStoryRework.AI
{
    public static class ReparationReseau
    {
        static AccessTools.FieldRef<PlacedBlockDamageReceiver, bool> _ready;
        static AccessTools.FieldRef<PlacedBlockDamageReceiver, object> _bd;

        internal static void Init(Harmony h)
        {
            _ready = AccessTools.FieldRefAccess<PlacedBlockDamageReceiver, bool>("_ready");
            _bd = AccessTools.FieldRefAccess<PlacedBlockDamageReceiver, object>("_bd");
            h.Patch(AccessTools.Method(typeof(PlacedBlockDamageReceiver), "currentHpChanged"),
                prefix: new HarmonyMethod(typeof(ReparationReseau).GetMethod("CurrentHpChangedPrefix")));
        }

        public static void CurrentHpChangedPrefix(PlacedBlockDamageReceiver __instance)
        {
            try
            {
                if (!_ready(__instance) && _bd(__instance) != null) _ready(__instance) = true;
            }
            catch { }
        }
    }
}
