// Garde-robe dans la roue du clic droit maintenu sur SON Bricktron (menus BuilderSelf, KnightSelf, ArcherSelf : un seul
// Bricktron sélectionné, roue ouverte sur lui-même).
// Les superpositions du plugin remplacent le premier emplacement vide (« Hole ») de ces trois menus par :
//   If: Condition_CsrGarderobe_<Archer|Batisseur|Chevalier>  →  Submenu: CsrGarderobe (8 boutons)   Else: Hole
// Boutons du sous-menu (BUTTON CsrGarderobe… de PieMenu_Buttons.txt, effets Event_CsrGarderobe_…) :
//   chapeau précédent / suivant, teinte, sac, appliquer à tous, tout retirer, tout retirer (tous : second clic
//   dans les 8 s pour confirmer), débloquer le palier suivant (grisé par Condition_CsrGarderobe_Abordable si les points
//   manquent, titre « Il manque N points »).
// Titres et infobulles sont réécrits à l'ouverture de la roue (postfix PieContenu.GetButtonData, « && » = texte tel
// quel) : objet actuel, prochain objet, points, prix ; le texte des language.csv n'est qu'un repli.
// Icônes : le même postfix remplace « sprite » (Sprite) et/ou « icone » (Texture) de la table, remplies par le jeu depuis
// le champ Icon de PieMenu_Buttons.txt, par les dessins du plugin (Ressources\roue_*_64.png, garderobe_64 pour le
// sous-menu) ; « iconeGris » (bouton grisé) reçoit leur copie grisée s'il était rempli. Image absente : l'icône du jeu
// choisie dans les superpositions reste (repli).
// Commandes et conditions enregistrées dans Brix.Legacy.Instructions comme PortailRoue (plugin Magique).
// Tout est local : rien n'est envoyé aux autres joueurs (V1, voir docs/QUESTIONS.md).
using System;
using System.Collections;
using System.Reflection;
using Brix.Game.AI;
using CastleStoryRework.AI;
using CastleStoryRework.Commun;
using HarmonyLib;
using UnityEngine;

namespace CastleStoryRework.Garderobe
{
    public static class GarderobeRoue
    {
        const string Prefixe = "CsrGarderobe";
        // une condition par menu (Archer, Batisseur, Chevalier) : les @DEJA des superpositions restent distincts
        static readonly string[] Conds = { "Condition_CsrGarderobe_Archer", "Condition_CsrGarderobe_Batisseur", "Condition_CsrGarderobe_Chevalier" };
        const string CondAbordable = "Condition_CsrGarderobe_Abordable";
        const string CmdChapeauPrec = "Event_CsrGarderobe_ChapeauPrec", CmdChapeauSuiv = "Event_CsrGarderobe_ChapeauSuiv",
                     CmdTeinte = "Event_CsrGarderobe_Teinte", CmdSac = "Event_CsrGarderobe_Sac",
                     CmdTous = "Event_CsrGarderobe_Tous", CmdRetirer = "Event_CsrGarderobe_Retirer",
                     CmdRetirerTous = "Event_CsrGarderobe_RetirerTous", CmdDebloquer = "Event_CsrGarderobe_Debloquer";
        static readonly object Vrai = true, Faux = false;

        static IDictionary _commandes, _conditions;
        static FieldInfo _objet, _boutonNom;
        static float _prochain;
        static bool _echec, _fait, _journalCommande, _journalTextes, _journalRoue, _journalIcones, _journalIconesErreur;

        internal static void Init(Harmony h)
        {
            try
            {
                Type pie = AccessTools.TypeByName("Brix.Legacy.PieContenu");
                Type bouton = pie == null ? null : pie.GetNestedType("Bouton", BindingFlags.Public | BindingFlags.NonPublic);
                _boutonNom = bouton == null ? null : AccessTools.Field(bouton, "nom");
                if (_boutonNom == null) throw new Exception("PieContenu.Bouton.nom introuvable");
                h.Patch(AccessTools.Method(pie, "GetButtonData"), postfix: new HarmonyMethod(typeof(GarderobeRoue).GetMethod("GetButtonDataPostfix")));
                Plugin.Log.LogInfo("Patch OK : PieContenu.GetButtonData (textes de la garde-robe dans la roue)");
            }
            catch (Exception e) { Plugin.Log.LogError("[Garde-robe] roue : patch PieContenu.GetButtonData échoué (titres génériques) : " + e.Message); }
        }

        // dictionnaires remplis par Instructions.Batire au chargement : essai toutes les 2 s, puis vérification toutes les 10 s
        internal static void Tick()
        {
            if (_echec || Time.realtimeSinceStartup < _prochain) return;
            _prochain = Time.realtimeSinceStartup + (_fait ? 10f : 2f);
            if (Superpositions.Sauter("Garde-robe : sous-menu « Garde-robe » de la roue du Bricktron")) { _echec = true; return; }
            Ajouter();
        }

        static void Ajouter()
        {
            try
            {
                if (_commandes == null)
                {
                    Type ins = AccessTools.TypeByName("Brix.Legacy.Instructions");
                    if (ins == null) { _echec = true; Plugin.Log.LogWarning("[Garde-robe] roue : classe Instructions introuvable, pas de garde-robe."); return; }
                    FieldInfo f = AccessTools.Field(ins, "commendes");
                    FieldInfo fc = AccessTools.Field(ins, "conditions");
                    _objet = AccessTools.Field(ins, "objet");
                    _commandes = f == null ? null : f.GetValue(null) as IDictionary;
                    _conditions = fc == null ? null : fc.GetValue(null) as IDictionary;
                    if (_commandes == null || _conditions == null || _objet == null)
                    {
                        _echec = true;
                        Plugin.Log.LogWarning("[Garde-robe] roue : Instructions.commendes / conditions / objet introuvable, pas de garde-robe.");
                        return;
                    }
                }
                if (!_commandes.Contains("Action_MoveTo")) return;
                _fait = true;
                if (_commandes.Contains(CmdDebloquer) && _commandes.Contains(CmdRetirerTous) && _conditions.Contains(Conds[0])) return;
                _commandes[CmdChapeauPrec] = new Action(() => Executer(0));
                _commandes[CmdChapeauSuiv] = new Action(() => Executer(1));
                _commandes[CmdTeinte] = new Action(() => Executer(2));
                _commandes[CmdSac] = new Action(() => Executer(3));
                // n° 4 : ancien bouton « Prénom », retiré le 20/12/2026 (numéros suivants inchangés)
                _commandes[CmdTous] = new Action(() => Executer(5));
                _commandes[CmdRetirer] = new Action(() => Executer(6));
                _commandes[CmdDebloquer] = new Action(() => Executer(7));
                _commandes[CmdRetirerTous] = new Action(() => Executer(8));
                for (int i = 0; i < Conds.Length; i++) _conditions[Conds[i]] = new Func<object>(Visible);
                _conditions[CondAbordable] = new Func<object>(Abordable);
                if (_journalCommande) return;
                _journalCommande = true;
                Plugin.Log.LogInfo("[Garde-robe] roue : 8 boutons et 4 conditions enregistrés ; " + _commandes.Count + " commandes, " + _conditions.Count + " conditions.");
            }
            catch (Exception e) { _echec = true; Plugin.Log.LogError("[Garde-robe] roue : enregistrement des boutons échoué : " + e); }
        }

        // Bricktron visé par la roue (Instructions.objet), s'il est à soi
        static Labor Vise()
        {
            if (_objet == null) return null;
            object o = _objet.GetValue(null);
            GameObject go = o as GameObject;
            if (go == null && o is Component) go = ((Component)o).gameObject;
            Labor l = go == null ? null : go.GetComponentInParent<Labor>();
            return Apparence.EstAMoi(l) ? l : null;
        }

        static object Visible()
        {
            try
            {
                bool v = Plugin.Activer.Value && Sources.ModeAutorise && Vise() != null;
                if (v && !_journalRoue)
                {
                    _journalRoue = true;
                    Plugin.Log.LogInfo("[Garde-robe] roue : sous-menu « Garde-robe » proposé (première ouverture).");
                }
                return v ? Vrai : Faux;
            }
            catch { return Faux; }
        }

        static object Abordable()
        {
            try { return Points.Abordable(Points.VoieCourante) ? Vrai : Faux; }
            catch { return Faux; }
        }

        static void Executer(int action)
        {
            try
            {
                if (action == 7) { Points.Debloquer(Points.VoieCourante); return; }
                if (action == 8) { Apparence.DemandeToutRetirerTous(false); return; }
                Labor l = Vise();
                if (l == null) { Bandeau.Message("Visez un de vos Bricktrons.", "Aim at one of your Bricktrons."); return; }
                switch (action)
                {
                    case 0: Apparence.ChapeauSuivant(l, -1); break;
                    case 1: Apparence.ChapeauSuivant(l, 1); break;
                    case 2: Apparence.TeinteSuivante(l); break;
                    case 3: Apparence.SacSuivant(l); break;
                    case 5: Apparence.AppliquerATous(l); break;
                    case 6: Apparence.ToutRetirer(l); break;
                }
                if (Plugin.JournalDetaille.Value)
                    Plugin.Log.LogInfo("[Garde-robe] " + Nom(l) + " : " + Apparence.Resume(Apparence.Trouver(l), true) + ".");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Garde-robe] roue : bouton n°" + action + " : " + (e.InnerException ?? e).Message); }
        }

        static string Nom(Labor l)
        {
            return Apparence.NomMetier(l);
        }

        // ---------------------------------------------------------------- textes
        public static void GetButtonDataPostfix(object __0, Hashtable __result)
        {
            try
            {
                if (__0 == null || __result == null || _boutonNom == null) return;
                string nom = _boutonNom.GetValue(__0) as string;
                if (nom == null || !nom.StartsWith(Prefixe, StringComparison.Ordinal)) return;
                Labor l = Vise();
                Tenue t = Apparence.Trouver(l);
                string titre = null, aide = null;
                switch (nom)
                {
                    case "CsrGarderobe":
                        titre = Langue.T("Garde-robe", "Wardrobe") + (l != null ? " : " + Nom(l) : "");
                        aide = Langue.T("Habiller ce Bricktron.", "Dress this Bricktron.") + PointsDuMode() + Prochain();
                        break;
                    case "CsrGarderobeChapeauPrec":
                    case "CsrGarderobeChapeauSuiv":
                    {
                        int sens = nom == "CsrGarderobeChapeauSuiv" ? 1 : -1;
                        int i = Apparence.Suivant(t == null ? 0 : Apparence.ChapeauEffectif(t), Catalogue.Chapeaux.Length, sens, 0);
                        titre = (sens > 0 ? Langue.T("Chapeau suivant", "Next hat") : Langue.T("Chapeau précédent", "Previous hat")) + " : "
                              + (i < 0 ? Langue.T("aucun chapeau débloqué", "no hat unlocked") : Catalogue.NomChapeau(i));
                        aide = Langue.T("Actuel : ", "Current: ") + Catalogue.NomChapeau(t == null ? 0 : Apparence.ChapeauEffectif(t)) + Cache(t, 0)
                             + Langue.T(". Un casque de métier passe avant le chapeau.", ". A profession helmet takes priority over the hat.");
                        break;
                    }
                    case "CsrGarderobeTeinte":
                    {
                        int i = Apparence.Suivant(t == null ? 0 : Apparence.TeinteEffective(t), Catalogue.NombreTeintes, 1, 1);
                        titre = Langue.T("Teinte du chapeau : ", "Hat tint: ") + (i < 0 ? Langue.T("aucune teinte débloquée", "no colour unlocked") : Catalogue.NomTeinte(i));
                        aide = Langue.T("Actuelle : ", "Current: ") + Catalogue.NomTeinte(t == null ? 0 : Apparence.TeinteEffective(t)) + Cache(t, 1) + ".";
                        break;
                    }
                    case "CsrGarderobeSac":
                    {
                        int i = Apparence.Suivant(t == null ? 0 : Apparence.SacEffectif(t), Catalogue.Accessoires.Length, 1, 2);
                        titre = Langue.T("Sac ou écharpe : ", "Bag or scarf: ") + (i < 0 ? Langue.T("aucun sac débloqué", "no bag unlocked") : Catalogue.NomAccessoire(i));
                        aide = Langue.T("Actuel : ", "Current: ") + Catalogue.NomAccessoire(t == null ? 0 : Apparence.SacEffectif(t)) + Cache(t, 2)
                             + Langue.T(". Un carquois ou un objet de métier passe avant.", ". A quiver or profession item takes priority.");
                        break;
                    }
                    case "CsrGarderobeTous":
                        titre = Langue.T("Appliquer à tous", "Apply to all");
                        aide = Langue.T("Copie le chapeau, la teinte et le sac de ce Bricktron sur vos Bricktrons du même métier qui n'ont encore rien.",
                                        "Copies this Bricktron's hat, tint and bag to your Bricktrons of the same profession that have nothing yet.");
                        break;
                    case "CsrGarderobeRetirer":
                        titre = Langue.T("Tout retirer", "Remove all");
                        aide = Langue.T("Retire chapeau, teinte et sac de ce Bricktron.", "Removes this Bricktron's hat, tint and bag.");
                        break;
                    case "CsrGarderobeRetirerTous":
                        titre = Apparence.ConfirmationTousRoue ? Langue.T("Confirmer : tout retirer (tous)", "Confirm: remove all (everyone)")
                                                               : Langue.T("Tout retirer (tous)", "Remove all (everyone)");
                        aide = Langue.T("Retire chapeau, teinte et sac de tous vos Bricktrons. Second clic dans les 8 s pour confirmer ; points et paliers gardés.",
                                        "Removes hat, tint and bag from all your Bricktrons. Click again within 8 s to confirm; points and tiers are kept.");
                        break;
                    case "CsrGarderobeDebloquer":
                    {
                        // « Débloquer » achète dans la voie du mode de la partie, avec ses points (refonte du 20/12/2026)
                        int voie = Points.VoieCourante;
                        int type = Points.TypeDeVoie(voie);
                        int p = Points.ProchainPalier(voie);
                        if (voie == Catalogue.HorsVoie)
                        {
                            titre = Langue.T("Pas de tenue à débloquer dans ce mode", "No outfit to unlock in this mode");
                            aide = Points.TypeCourant == Points.Rival
                                 ? Langue.T("Les tenues de Rival sont à venir.", "Rival outfits are coming.") + PointsDuMode()
                                 : Langue.T("Les tenues se débloquent en Invasion et en Conquête.", "Outfits are unlocked in Invasion and Conquest.");
                        }
                        else if (p == 0)
                        {
                            titre = type == Points.Invasion ? Langue.T("Toutes les tenues d'Invasion sont débloquées", "All Invasion outfits unlocked")
                                                            : Langue.T("Toutes les tenues de Conquête sont débloquées", "All Conquest outfits unlocked");
                            aide = PointsDuMode().TrimStart();
                        }
                        else
                        {
                            int prix = Points.Prix(p), solde = Points.Solde(type);
                            string debloquer = string.Format(Langue.T("Débloquer le palier {0} ({1})", "Unlock tier {0} ({1})"), p, Points.TextePoints(type, prix));
                            string contenu = Langue.T("Contenu : ", "Contents: ") + Catalogue.ContenuPalier(voie, p) + "." + PointsDuMode();
                            if (solde >= prix) { titre = debloquer; aide = contenu; }
                            else
                            {
                                // bouton grisé par la condition (décision du 20/12/2026, #43) : le titre dit ce qui manque
                                titre = Langue.T("Il manque ", "") + Points.TextePoints(type, prix - solde) + Langue.T("", " more needed");
                                aide = debloquer + ". " + contenu;
                            }
                        }
                        break;
                    }
                }
                if (titre != null) __result["titre"] = "&&" + titre;
                if (aide != null) __result["tooltip"] = "&&" + aide;
                PoserIcone(nom, __result);
            }
            catch (Exception e)
            {
                if (_journalTextes) return;
                _journalTextes = true;
                Plugin.Log.LogWarning("[Garde-robe] roue : texte d'un bouton : " + e.Message);
            }
        }

        // image du plugin pour chaque bouton du sous-menu (noms sans extension de Ressources\*.png)
        static string ImageBouton(string nom)
        {
            switch (nom)
            {
                case "CsrGarderobe": return "garderobe_64";
                case "CsrGarderobeChapeauPrec": return "roue_chapeau_prec_64";
                case "CsrGarderobeChapeauSuiv": return "roue_chapeau_suiv_64";
                case "CsrGarderobeTeinte": return "roue_teinte_64";
                case "CsrGarderobeSac": return "roue_sac_64";
                case "CsrGarderobeTous": return "roue_tous_64";
                case "CsrGarderobeRetirer": return "roue_retirer_64";
                case "CsrGarderobeRetirerTous": return "roue_retirer_tous_64";
                case "CsrGarderobeDebloquer": return "roue_debloquer_64";
            }
            return null;
        }

        // sprites et textures en cache (Ressources) : aucune allocation après le premier affichage
        static void PoserIcone(string nom, Hashtable table)
        {
            try
            {
                string image = ImageBouton(nom);
                if (image == null) return;
                Sprite s = Ressources.SpriteDe(image);
                if (s == null) return;                                    // repli : icône du jeu
                // seules les clés déjà remplies par le jeu changent : le chemin d'affichage de la roue reste le sien ;
                // aucune remplie (Icon inconnu) : les deux sont posées
                bool sp = table["sprite"] != null, ic = table["icone"] != null;
                if (sp || !ic) table["sprite"] = s;
                if (ic || !sp) table["icone"] = s.texture;
                if (table["iconeGris"] != null)
                {
                    Texture2D g = Ressources.Grise(image);
                    if (g != null) table["iconeGris"] = g;
                }
                if (_journalIcones) return;
                _journalIcones = true;
                Plugin.Log.LogInfo("[Garde-robe] roue : icônes du plugin posées sur les boutons de la garde-robe.");
            }
            catch (Exception e)
            {
                if (_journalIconesErreur) return;
                _journalIconesErreur = true;
                Plugin.Log.LogWarning("[Garde-robe] roue : icône d'un bouton (icône du jeu gardée) : " + e.Message);
            }
        }

        // « (Œil, caché : palier 3 d'Invasion à racheter) » quand l'objet noté est verrouillé
        static string Cache(Tenue t, int genre)
        {
            if (t == null) return "";
            int i = genre == 0 ? t.Chapeau : (genre == 1 ? t.Teinte : t.Sac);
            int effectif = genre == 0 ? Apparence.ChapeauEffectif(t) : (genre == 1 ? Apparence.TeinteEffective(t) : Apparence.SacEffectif(t));
            if (i <= 0 || effectif == i) return "";
            string nom = genre == 0 ? Catalogue.NomChapeau(i) : (genre == 1 ? Catalogue.NomTeinte(i) : Catalogue.NomAccessoire(i));
            return Langue.T(" (" + nom + " caché, objet verrouillé)", " (" + nom + " hidden, item locked)");
        }

        // « Points d'Invasion : 2 870. » pour le mode de la partie (rien hors des modes à points)
        static string PointsDuMode()
        {
            int type = Points.TypeCourant;
            if (type == Points.Aucun) return "";
            return " " + Langue.T("Points : ", "Points: ") + Points.TextePoints(type, Points.Solde(type)) + ".";
        }

        static string Prochain()
        {
            int voie = Points.VoieCourante;
            int p = Points.ProchainPalier(voie);
            if (p == 0) return "";
            return string.Format(Langue.T(" Prochain palier : {0}.", " Next tier: {0}."), Points.TextePoints(Points.TypeDeVoie(voie), Points.Prix(p)));
        }
    }
}
