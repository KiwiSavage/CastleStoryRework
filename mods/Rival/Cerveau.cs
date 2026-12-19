// Cerveau : fonctions publiées au Lua de la Conquête pour le Rival (le cerveau lui-même est en Lua, dans les
// superpositions de conquest/serverside.lua, car il manipule les objets du mode de jeu : cristaux, raids, Spawner).
//
// Fonctions Lua (serveur seul), publiées par un postfix de Project.RegisterClass(Script) :
//   CsrRivalReglages(difficulte) -> table des réglages F1 convertis par la difficulté du preset Rival choisi
//     (« Facile », « Normal », « Difficile » : sv_Settings.csrRivalDifficulte, écrit par le preset du mode Rival).
//   CsrRivalNote(code, a, b, c, d, e) : journal BepInEx et messages à l'écran (codes ci-dessous, dans Note).
//   CsrRivalDemarrer(faction) : faction Rival ennemie de toutes les autres (joueurs et Corrompus), dans les deux sens.
//   CsrRivalPas() -> secondes de jeu écoulées depuis le dernier pas rendu (0 tant que moins de 5 s) : le cerveau décide
//     toutes les 5 s environ, quel que soit le rythme de hk_SlowUpdate.
//   CsrRivalLibre(unité) : agent libre pour les ouvriers (les chevaliers et archers ne peuvent pas l'être : laissés tels
//     quels, leurs attaques passent par des ordres, voir Attaque.cs).
//   CsrRivalAssaut(n, cx, cy, cz, fx, fy, fz) -> 0 ou délai de nouvel essai, CsrRivalEnvoyer(unité, siLoin) -> vrai si
//   parti : attaque n° n (Attaque.cs, chemin vérifié avant l'envoi).
//   (Demarrer et Reglages retiennent aussi la faction et la difficulté : nom du mode affiché en partie, NomMode.cs.)
//   CsrRivalMetier(unité) -> 0 ouvrier, 1 chevalier, 2 archer, 3 autre.
//   CsrRivalBase(faction, cx, cy, cz, px, py, pz) : pose de la base autour du cristal (c), porte vers le joueur (p).
//   CsrRivalBaseTexte() -> état de la base pour la sauvegarde ; CsrRivalBaseCharger(faction, texte) : reprise.
// La faction est une couleur Conquête sans propriétaire et non isAI : la victoire et la défaite restent celles du jeu
// (explosion des cristaux maison). Rien de tout cela n'est sauvegardé par le jeu : l'état du cerveau va dans
// SetSaveData("csr_rival", "Etat"), ignoré sans le plugin (la faction reste alors inerte).
using System;
using System.Collections.Generic;
using System.Globalization;
using Brix.Engine;
using Brix.Game;
using Brix.Game.AI;
using Brix.Lua;
using HarmonyLib;
using MoonSharp.Interpreter;
using UnityEngine;
using UnityEngine.Networking;

namespace CastleStoryRework.Rival
{
    internal static class Cerveau
    {
        const float PasMinimal = 5f;     // le cerveau décide toutes les 5 s (fiche : « sans calcul lourd »)

        static float _dernierPas = -1f;
        // Rival de la partie en cours (nom du mode affiché, NomMode.cs) : faction démarrée et difficulté lue par les réglages.
        internal static Faction FactionRival;
        internal static string Difficulte = "Normal";
        static readonly HashSet<string> _avertis = new HashSet<string>();

        internal static void Init(Harmony h)
        {
            try
            {
                h.Patch(AccessTools.Method(typeof(Project), "RegisterClass", new[] { typeof(Script) }),
                    postfix: new HarmonyMethod(typeof(Cerveau).GetMethod("RegisterClassPostfix")));
                Plugin.Log.LogInfo("Patch OK : Rival.Cerveau (Project.RegisterClass : CsrRivalReglages, CsrRivalNote, CsrRivalDemarrer, CsrRivalBase…)");
            }
            catch (Exception e) { Plugin.Log.LogError("Rival.Cerveau : patch échoué : " + e.Message); }
        }

        // ---------- Lua ----------

        // note « solo uniquement » déjà écrite pour cette partie (remise à faux à chaque nouveau script Lua de partie)
        static bool _noteSolo;

        public static void RegisterClassPostfix(Script script)
        {
            _noteSolo = false;
            try
            {
                script.Globals.Set("CsrRivalReglages", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try { return Reglages(script, Texte(a, 0)); }
                    catch (Exception e) { Avertir("CsrRivalReglages", e); return DynValue.Nil; }
                }));
                script.Globals.Set("CsrRivalNote", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try { Note(Texte(a, 0), Nombre(a, 1), Nombre(a, 2), Nombre(a, 3), Nombre(a, 4), Nombre(a, 5)); }
                    catch (Exception e) { Avertir("CsrRivalNote", e); }
                    return DynValue.Nil;
                }));
                script.Globals.Set("CsrRivalDemarrer", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try { Demarrer(FactionArg(a, 0)); }
                    catch (Exception e) { Avertir("CsrRivalDemarrer", e); }
                    return DynValue.Nil;
                }));
                script.Globals.Set("CsrRivalPas", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                    DynValue.NewNumber(Pas())));
                script.Globals.Set("CsrRivalLibre", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try { Libre(Composant(a, 0)); }
                    catch (Exception e) { Avertir("CsrRivalLibre", e); }
                    return DynValue.Nil;
                }));
                script.Globals.Set("CsrRivalAssaut", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try
                    {
                        return DynValue.NewNumber(Attaque.Assaut((int)Nombre(a, 0),
                            new Vector3((float)Nombre(a, 1), (float)Nombre(a, 2), (float)Nombre(a, 3)),
                            new Vector3((float)Nombre(a, 4), (float)Nombre(a, 5), (float)Nombre(a, 6))));
                    }
                    catch (Exception e) { Avertir("CsrRivalAssaut", e); return DynValue.NewNumber(0); }
                }));
                script.Globals.Set("CsrRivalEnvoyer", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try { return DynValue.NewBoolean(Attaque.Envoyer(Composant(a, 0), Nombre(a, 1) > 0)); }
                    catch (Exception e) { Avertir("CsrRivalEnvoyer", e); return DynValue.False; }
                }));
                script.Globals.Set("CsrRivalAttaqueEnCours", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                    DynValue.NewNumber(Attaque.EnCours ? 1 : 0)));
                script.Globals.Set("CsrRivalDistance", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try
                    {
                        Component u = Composant(a, 0);
                        if (u == null) return DynValue.NewNumber(1e9);
                        Vector3 v = new Vector3((float)Nombre(a, 1), (float)Nombre(a, 2), (float)Nombre(a, 3));
                        return DynValue.NewNumber((u.transform.position - v).magnitude);
                    }
                    catch (Exception e) { Avertir("CsrRivalDistance", e); return DynValue.NewNumber(1e9); }
                }));
                script.Globals.Set("CsrRivalMetier", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try { return DynValue.NewNumber(Metier(Composant(a, 0))); }
                    catch (Exception e) { Avertir("CsrRivalMetier", e); return DynValue.NewNumber(3); }
                }));
                script.Globals.Set("CsrRivalBase", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try
                    {
                        RivalBase.Lancer(FactionArg(a, 0),
                            new Vector3((float)Nombre(a, 1), (float)Nombre(a, 2), (float)Nombre(a, 3)),
                            new Vector3((float)Nombre(a, 4), (float)Nombre(a, 5), (float)Nombre(a, 6)));
                    }
                    catch (Exception e) { Avertir("CsrRivalBase", e); }
                    return DynValue.Nil;
                }));
                script.Globals.Set("CsrRivalBaseTexte", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try { return DynValue.NewString(RivalBase.Texte()); }
                    catch (Exception e) { Avertir("CsrRivalBaseTexte", e); return DynValue.NewString(""); }
                }));
                script.Globals.Set("CsrRivalBaseCharger", DynValue.NewCallback((ScriptExecutionContext c, CallbackArguments a) =>
                {
                    try { RivalBase.Charger(FactionArg(a, 0), Texte(a, 1)); }
                    catch (Exception e) { Avertir("CsrRivalBaseCharger", e); }
                    return DynValue.Nil;
                }));
            }
            catch (Exception e) { Plugin.Log.LogWarning("Rival : fonctions Lua non publiées : " + e.Message); }
        }

        static double Nombre(CallbackArguments a, int i)
        {
            if (a.Count <= i) return 0;
            DynValue v = a[i];
            return v.Type == DataType.Number ? v.Number : 0;
        }

        static string Texte(CallbackArguments a, int i)
        {
            if (a.Count <= i) return "";
            DynValue v = a[i];
            return v.Type == DataType.String ? v.String : "";
        }

        static Component Composant(CallbackArguments a, int i)
        {
            if (a.Count <= i || a[i].Type != DataType.UserData) return null;
            object o = null;
            try { o = a[i].ToObject<object>(); } catch { }
            return o as Component;
        }

        // Faction : le Lua passe son nom (« Red »…) ; un objet faction est aussi accepté.
        static Faction FactionArg(CallbackArguments a, int i)
        {
            if (a.Count <= i) return null;
            if (a[i].Type == DataType.String) return Faction.FindByName(a[i].String);
            Component c = Composant(a, i);
            if (c == null) return null;
            return c as Faction ?? c.GetComponent<Faction>();
        }

        // ---------- réglages ----------

        // La difficulté vient du preset du mode Rival (sv_Settings.csrRivalDifficulte), plus du réglage F1 supprimé.
        // Actif ne règle que l'affichage du mode au menu : une partie Rival commencée garde son Rival.
        static DynValue Reglages(Script script, string difficulte)
        {
            Difficulte = string.IsNullOrEmpty(difficulte) ? "Normal" : difficulte;
            double revenu = 1, intervalle = 1;
            bool vision = false;
            switch (difficulte)
            {
                case "Facile": revenu = 0.6; intervalle = 4.0 / 3.0; break;
                case "Difficile": revenu = 1.5; intervalle = 2.0 / 3.0; vision = true; break;
            }
            var t = new Table(script);
            t.Set("revenu", DynValue.NewNumber(Plugin.RevenuRival.Value * revenu));          // points par minute
            t.Set("intervalle", DynValue.NewNumber(Math.Round(Plugin.IntervalleAttaque.Value * intervalle))); // 0 = jamais
            t.Set("premiere", DynValue.NewNumber(Plugin.DelaiPremiereAttaque.Value));
            t.Set("defense", DynValue.NewNumber(Plugin.PartDefense.Value));
            t.Set("plafond", DynValue.NewNumber(Plugin.PlafondRival.Value));
            t.Set("budgetMax", DynValue.NewNumber(Math.Max(30, Plugin.PlafondRival.Value * 3)));
            t.Set("cout", DynValue.NewNumber(3));        // chevalier et archer (fiche, règle 5)
            t.Set("ouvriers", DynValue.NewNumber(6));    // ouvriers entretenus par le recrutement (4 au départ)
            t.Set("vision", DynValue.NewBoolean(vision));
            return DynValue.NewTable(t);
        }

        // ---------- faction ----------

        internal static string NomCouleur(Faction f)
        {
            if (f == null) return "?";
            // f.Name est le nom de l'objet Unity (« Faction ») ; la couleur est dans le champ du jeu lu par le Lua
            // (lua_FactionName, celui de Faction.FindByName : « Red », « Green »…)
            string n = f.lua_FactionName;
            if (string.IsNullOrEmpty(n)) n = f.Name;
            switch (n)
            {
                case "Red": return "Rouge";
                case "Green": return "Vert";
                case "Blue": return "Bleu";
                case "Orange": return "Orange";
                default: return n;
            }
        }

        static void Demarrer(Faction rival)
        {
            _dernierPas = -1f;   // nouvelle partie ou chargement : pas de grand pas compté depuis la partie précédente
            if (rival == null) { Plugin.Log.LogWarning("Rival : faction illisible, relations inchangées."); return; }
            FactionRival = rival;
            int n = 0;
            Faction[] toutes = UnityEngine.Object.FindObjectsOfType<Faction>();
            for (int i = 0; i < toutes.Length; i++)
            {
                Faction f = toutes[i];
                if (f == null || f == rival || f.NetworkIsSpectator || f.Name == "Neutral") continue;
                try
                {
                    rival.SetFactionRelation(f, Affiliation.Relation.Enemy);
                    f.SetFactionRelation(rival, Affiliation.Relation.Enemy);
                    n++;
                }
                catch (Exception e) { Avertir("relations " + f.Name, e); }
            }
            Plugin.Log.LogInfo("Rival : faction " + NomCouleur(rival) + " (uid " + rival.ID + "), ennemie de " + n + " faction(s).");
        }

        // ---------- unités ----------

        static float Pas()
        {
            float t = Time.time;
            if (_dernierPas < 0f || t < _dernierPas) { _dernierPas = t; return 0; }   // première décision ou nouvelle session
            float dt = t - _dernierPas;
            if (dt < PasMinimal) return 0;
            _dernierPas = t;
            return Math.Min(dt, 60f);   // après une longue pause du jeu (chargement, menu), pas de rattrapage massif
        }

        static void Libre(Component unite)
        {
            if (unite == null || !NetworkServer.active) return;
            Labor l = unite.GetComponent<Labor>();
            if (l == null) return;
            // chevalier, archer : « agent libre » invalide (ramené à « instinct seulement ») et écraserait un ordre d'attaque
            int m = Metier(unite);
            if (m == 1 || m == 2) return;
            if (l.Autonomy != AutonomyStatus.FreeAgent) l.Autonomy = AutonomyStatus.FreeAgent;
        }

        static int Metier(Component unite)
        {
            if (unite == null) return 3;
            Labor l = unite.GetComponent<Labor>();
            if (l == null || l.Occupation == null) return 3;
            switch (l.Occupation.CurrentJob)
            {
                case Occupation.Job.Knight: return 1;
                case Occupation.Job.Archer: return 2;
                case Occupation.Job.Builder: return 0;
                default: return 3;
            }
        }

        // ---------- journal et messages ----------

        static void Note(string code, double a, double b, double c, double d, double e)
        {
            switch (code)
            {
                case "alerte":
                    Plugin.Log.LogInfo("Rival : attaque n° " + (int)a + " dans 30 s.");
                    Ecran("Le Rival prépare une attaque !", "The Rival is preparing an attack!");
                    break;
                case "attaque":
                    Plugin.Log.LogInfo("Rival : budget " + (int)a + ", attaque n° " + (int)b + " lancée (" + (int)c
                                       + " chevaliers, " + (int)d + " archers).");
                    break;
                case "attaque_vide":
                    Plugin.Log.LogInfo("Rival : attaque n° " + (int)a + " annulée, aucun soldat disponible (budget " + (int)b + ").");
                    break;
                case "bilan":
                    Plugin.Log.LogInfo("Rival : budget " + (int)a + ", " + (int)b + " ouvriers, " + (int)c + " chevaliers, "
                                       + (int)d + " archers ; prochaine attaque dans " + Duree(e) + ".");
                    break;
                case "depart":
                    Plugin.Log.LogInfo("Rival : départ, " + (int)a + " ouvriers, " + (int)b + " chevaliers, " + (int)c
                                       + " archers ; première attaque dans " + Duree(d) + ".");
                    break;
                case "points":
                    Plugin.Log.LogWarning("Rival : la carte n'a qu'un point de départ, partie sans Rival.");
                    Ecran("Cette carte n'a qu'un point de départ : partie sans Rival.",
                          "This map has a single starting point: no Rival.");
                    break;
                case "solo":
                    // le cerveau la demande à chaque pas : une seule ligne par partie
                    if (_noteSolo) break;
                    _noteSolo = true;
                    Plugin.Log.LogInfo("Rival : partie multijoueur, le Rival ne fait rien (mode solo uniquement).");
                    break;
                case "couleur":
                    Plugin.Log.LogWarning("Rival : aucune couleur libre, partie sans Rival.");
                    break;
                case "sans_cristal":
                    Plugin.Log.LogWarning("Rival : pas de cristal maison pour le Rival (point de départ manquant), partie sans Rival.");
                    Ecran("Pas de place pour le Rival sur cette carte : partie sans Rival.",
                          "No room for the Rival on this map: no Rival.");
                    break;
                case "corrompus":
                    Plugin.Log.LogInfo("Rival : aucun cristal corrompu sur la carte (points de départ tous pris), attaques corrompues coupées.");
                    break;
                case "partie":
                    // début d'une partie (nouvelle ou chargée) : rien ne reste de la précédente
                    FactionRival = null;
                    Difficulte = "Normal";
                    Attaque.Arreter();
                    break;
                case "fin":
                    RivalBase.Arreter();
                    Attaque.Arreter();
                    Plugin.Log.LogInfo("Rival : cristal maison détruit, le Rival est vaincu.");
                    break;
                case "charge":
                    Plugin.Log.LogInfo("Rival : état rechargé (budget " + (int)a + ", attaque n° " + (int)(b + 1)
                                       + " dans " + Duree(c) + ", garnison " + (d > 0 ? "retrouvée" : "recréée") + ").");
                    break;
                case "vision":
                    Plugin.Log.LogInfo("Rival : vision globale activée.");
                    break;
                case "inactif":
                    Plugin.Log.LogInfo("Rival : inactif, état conservé (sauvegarde avec un Rival, réglages du Rival indisponibles).");
                    break;
                case "repartition":
                    Plugin.Log.LogInfo("Rival : " + (int)a + " cristal(aux) corrompu(s) gardé(s) sur " + (int)b + " (moitié, le Rival a son point de départ).");
                    break;
                default:
                    Plugin.Log.LogInfo("Rival : " + code);
                    break;
            }
        }

        static string Duree(double secondes)
        {
            if (secondes <= 0) return "jamais";
            int s = (int)Math.Round(secondes);
            return (s / 60) + " min " + (s % 60).ToString("00", CultureInfo.InvariantCulture) + " s";
        }

        static void Ecran(string fr, string en)
        {
            try { GameSignals.Invoke(GameSignals.OnAutoFadeDialog, Commun.Langue.T(fr, en), 6f); }
            catch (Exception e) { Avertir("message", e); }
        }

        internal static void Avertir(string ou, Exception e)
        {
            string cle = ou + "|" + e.GetType().Name;
            if (_avertis.Count < 50 && _avertis.Add(cle)) Plugin.Log.LogWarning("Rival : " + ou + " : " + e.Message);
        }
    }
}
