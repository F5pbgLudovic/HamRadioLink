# HamRadioLink — par F5PBG, 2026

*[English version below](#english)*

**HamRadioLink** est une télécommande Windows pour postes radio : elle reproduit la **face avant** du poste à l'écran et le pilote par **CAT** (Yaesu, Kenwood, Elecraft) ou **CI-V** (Icom, Xiegu), comme si vous étiez devant. Logiciel **portable** : un seul `HamRadioLink.exe`, aucune installation, aucune bibliothèque tierce.

![HamRadioLink — Yaesu FT-2000 (poste virtuel)](docs/ft2000.png)

![HamRadioLink — Yaesu FTdx10 (poste virtuel)](docs/ftdx10.png)

![HamRadioLink — Yaesu FT-817 (poste virtuel)](docs/ft817.png)

![HamRadioLink — Icom IC-7300 avec spectre et waterfall (poste virtuel)](docs/ic7300.png)

*Captures réalisées avec le poste virtuel intégré (simulateur).*

## Postes pris en charge (125 ; la liste déroulante est triée par ordre alphabétique)

| Marque | Postes |
|---|---|
| **Yaesu** (CAT ASCII) | FT-2000, FTdx5000 (face avant complète), FTdx10, FT-450D, FT-710, FT-891, FT-950, FT-991A, FTdx101D/MP, FTdx3000, FTdx1200, FTdx9000, FTX-1 |
| **Yaesu** (anciens protocoles à bloc d'état, d'après Hamlib) | FT-100, FT-600, FT-736R, FT-747GX, FT-757GX / GXII, FT-767GX, FT-840, FT-890, FT-900, FT-920, FT-990, FT-1000 / D / MP / Mark-V / Mark-V Field — fréquence, mode, PTT seulement, **sans manuel CAT : à vérifier** (FT-736R et FT-757GX : le poste ne renvoie rien) |
| **Yaesu** (binaire 5 octets) | FT-817 / 818, FT-857, FT-897, FT-847, FT-650 — jeu de commandes de base (fréquence, mode, PTT, split, CLAR, A/B, S-mètre, puissance), **sans manuel CAT : à vérifier** |
| **Icom** (CI-V, 55 postes) | IC-7000, 7100, 7200, 7300, 7300MK2, 7400, 7410, 7600, 7610, 7700, 7760, 7800, 7850, 7851, 705, 905, 9100, 9700, 756 / PRO / PROII / PROIII, 746 / PRO, 718, 78, 703, 706 / MKII / MKIIG, 707, 736, 737, 738, 775, 820H, 821H, 910H, 970, 725, 726, 728, 729, 735, 751/A, 761, 765, 781, 271, 275, 375, 471, 475, 575, 1275 |
| **Xiegu** (CI-V) | G90, X108G, X5105, X6100, X6200 |
| **Kenwood** | TS-480, TS-890, TS-590S/SG, TS-990S, TS-2000, TS-B2000, TS-870S, TS-570, TS-850S, TS-50S, TS-60S, TS-450S, TS-690S, TS-790, TS-930S, TS-940S, TS-950S/SDX, TS-440S, TS-140S, TS-680S, TS-711, TS-811 |
| **Elecraft** | K4, K3 / K3S, KX3, KX2, K2 |

## Fonctions

**Face avant et réglages**
- **Face avant fidèle** : afficheurs de fréquence (clic sur un chiffre, molette, saisie), vumètres (barres ↔ aiguille par clic droit), boutons, potentiomètres, molette d'accord, bandes et modes, deux récepteurs quand le poste en a deux.
- **Vue config** : tout se déplace et se redimensionne à la souris ; **Valider**, **Retour arrière** (illimité) et **Réinit**. **Clic droit sur un élément** : la commande CAT / CI-V est visible et **modifiable** (test de lecture, bouton « Défaut »). **Ajouter** crée un élément à partir des commandes **du poste choisi**.
- **Paramètres ⚙** : couleurs de l'interface (dont fond des touches actives, voile des verrous, bouton de connexion vert / rouge), niveau du voile, molette, vumètres, **réinitialisation de tous les verrous**, **journal des commandes**, commande manuelle. **Export / import ⇅** des réglages, dispositions et réglages du poste.
- **Export / import ⇅ par parties** : logiciel et dispositions, réglages du poste, menu interne du poste (6 Yaesu) ; **commandes de nombreux postes contrôlées contre les manuels CAT officiels** (Yaesu, Kenwood, Icom).
- **Verrous** par clic droit sur n'importe quel organe (une seule touche d'une rangée de modes / bandes) et **touche Lock** qui bloque tout le programme.
- **Touche PTT** verte au repos, rouge en émission ; **clic droit = délai de sécurité TX** (jusqu'à 30 min, compte à rebours, coupure automatique) ; **micro du PC vers le poste** : le même menu envoie le micro choisi sur la carte son reliée au poste (aussi dans Paramètres ⚙). **Bouton TUNE** (tonalité 1500 Hz sur la carte son du poste, PTT ou VOX, couleurs et durée dans Paramètres ⚙).
- **Journal de trafic (bouton LOG, 1.0)** : base MariaDB au choix ou intégrée, import ADIF / partage d'une base existante, **QSO de WSJT-X reçus automatiquement** (ports réglables dans Paramètres ⚙), distance calculée à chaque contact, **DX Cluster** (échelle de la bande avec curseurs VFO A / B, clic sur un indicatif = le poste se règle, alertes sonores), **40 thèmes** aux couleurs personnalisables. Gardez une sauvegarde ADIF.
- **Échelles et étalonnage (1.2, tous les postes)** : puissance max par poste, vumètres Po (en watts), SWR (1 à ∞), ALC (bleu puis rouge), COMP (dB), Id (A), Vdd (V), étalonnés par quelques mesures (Paramètres ⚙ > Réglage S-mètre puissance / autres S-mètres / Width, CONT, RF PWR) ; le FT-2000 / FT-2000D est livré avec un étalonnage et une disposition d'origine.
- **Menu interne du poste (1.2, postes Yaesu à commande EX)** : bouton **MENU**, table des menus avec noms et valeurs possibles du manuel (FT-2000 complet, FT-950, FT-991A, FTdx3000), valeurs lues dans le poste et modifiables (relecture de contrôle, confirmation pour les menus critiques, bandeau d'avertissement), noms et listes corrigeables par clic droit.
- **Vue config (1.2)** : bouton **Aligner** (même taille pour les boutons de même forme d'une section, Retour arrière pour annuler) ; **journal** : zoom du texte par zone (− / + / ↺), colonnes ajustables (↔), bouton QRZCQ, 40 thèmes.
- **FT-991A (1.3)** : bandes 144 / 430 MHz, CLAR, DT GAIN, MIC EQ, CTCSS / DCS, AMS du C4FM.
- **FTdx10 / FT-991A DF5DP / TUNE (1.4)** : MIC EQ, FT8/FT4... (retour au mode d'avant), PROC retrouve son niveau, poste FT-991A DF5DP, fréquences sur 9 chiffres, puissance de consigne pendant le TUNE.
- **Journal (1.5)** : 23 langues (Configuration > Langue), durée des spots 5-30 min, 13 thèmes de plus, annuler / refaire, copier / couper / coller, changement de bande par lot, poste non connecté = ordres refusés.
- **Dispositions intégrées (1.6)** : FT-991A DF5DP, FTdx10, FTdx5000, FT-2000 sans fichier dans data ; anciens fichiers FT-991A inversés rangés automatiquement.
- **Journaux en ligne et son de réception (1.7)** : envoi vers QRZ.com, Club Log (jeton), HRDLog.net, QRZCQ.com, HamQTH, World Radio League, eQSL et LoTW ; fenêtre « envoyer à tous » avec date de départ ; **envoi automatique** des nouveaux contacts (instantané, 30 min, 1 h, 2 h ou à la fermeture du log ; reprise après coupure) ; bouton Alertes (perte de liaison, alarme ROS, horodatées, gardées 7 jours) ; recherche dans le journal (loupe), colonnes déplaçables ; **réception du poste sur le PC** (clic droit sur le bouton de volume AF) avec option pour couper le haut-parleur du poste.
- **Menu et S-mètre du FTdx10 (1.8)** : touche MENU (menu complet du poste dans une fenêtre), égaliseur du micro, NB / DNR / VOX / NOTCH par clic droit, CLAR RX et TX indépendants, **grand S-mètre à aiguille** (FTdx10, FT-2000, ajout possible ailleurs), étalonnage du ROS pour tous les postes, démarrage sans commande avant lecture complète du poste, état d'avant FT8 rétabli ; journal : RST selon le mode, sauvegarde et restauration de la base, case « ne pas transmettre les commentaires ».
- **Égaliseur audio 10 bandes (1.9, noise gate 1.10, 50 Hz à 10 kHz 1.11)** : sur le PC, en émission (avec noise gate, compresseur / limiteur, clic droit sur PTT) et en réception (clic droit sur le volume AF), courbe en direct et préréglages.
- **Thèmes, azimut, rotor (1.14)** : 115 thèmes classés du plus clair au plus sombre, création / export / import de thèmes, azimut dans la fenêtre Add, menu **Rotor** (plus de 40 modèles Yaesu, WiMo…, GS-232 / Hy-Gain / SPID / Easycomm / réseau, étalonnage), heure de fin qui suit le PC, FT-2000 : menus relus en continu + bouton EXT-GND PA.
- **Doublons (1.15)** : Outils > **Vérifier les doublons** du journal : rapport cliquable (une ligne par doublon, ±120 s, même indicatif et bande), suppression seulement après accord, champs manquants reportés sur le contact gardé.
- **Serveur HRD DDE pour HDSDR + Masquer un journal (1.20 à 1.45)** : HDSDR suit le poste et le pilote par DDE (case dans Serveur) ; Affichage > Masquer le journal X ; mode du VFO B dans le serveur de commande ; FT-2000 MD03/MD07 comme la touche CW ; mise à jour sans blocage de la fenêtre (1.23) ; clic gauche sur un volume = mute, scope LEVEL + SCOPE et aiguilles ALC/VDD du FTdx10, étalonnage non bloquant (1.24) ; fenêtre réductible jusqu à 220 px, proportions gardées (1.25) ; TUNE du FT-2000 coupe EXT-GND PA le temps de l émission (1.26) ; touche FT8/FT4, S-mètre à aiguille sur presque tous les postes, faces avant relues avec les manuels CAT (1.27) ; sélection du journal conservée après envoi, bargraphes d activité des bandes du cluster (1.28) ; colonne Commentaire sans ralentissement (1.29) ; look acier brossé du FT-991A DF5DP, option par poste (1.30) ; touches et vernier affinés, FT8/FT4 conservé après redémarrage (1.31) ; Mesure ROS, gestion de l'interface Bluetooth, source du VOX, commande IP FT8/FT4 (1.32) ; bandeau de titre noir réglable (1.33) ; télécommande à distance (1.34 à 1.37) : application Android [PhoneHamRadioLink](https://github.com/F5pbgLudovic/PhoneHamRadioLink) et programme Windows [WebHamRadioLink](https://github.com/F5pbgLudovic/WebHamRadioLink), liaison TLS pour Internet, identifiant facultatif ; rapport d'envoi cliquable sur les erreurs, « + » du journal masquable, export / import TXT des menus du poste (1.39) ; gestion Bluetooth sans blocage (réinitialisation automatique sur perte de liaison, alerte sonore réglable), fenêtres rouvertes sur l'écran de l'application (1.40).
- **1.47 (télécommande 4G, mémoires, égaliseur)** : (1) **Accès depuis la 4G** : Serveur > « Télécommande Android » > bloc **DDNS** : case « Mettre à jour mon nom d'hôte », service au choix (No-IP, Dynu, FreeDNS, DuckDNS, ChangeIP, DynDNS), nom d'hôte, identifiant et mot de passe (DuckDNS : le jeton va dans « Mot de passe »), bouton « Mettre à jour maintenant ». HamRadioLink lit son adresse publique toutes les 5 minutes et ne contacte le service que si elle change (et au moins tous les 7 jours, pour que le nom ne soit pas supprimé). Sur la box : rediriger le port de la télécommande (7820 par défaut) vers le PC. Si le service refuse les identifiants, les essais s'arrêtent (pour ne pas faire bloquer le compte) ; avec la double authentification No-IP, utiliser les identifiants DDNS du nom d'hôte. L'adresse IP de l'ordinateur est affichée à côté de « Activer le serveur de commande ». (2) **Appui long du téléphone** (application PhoneHamRadioLink 1.05) : sur une flèche d'accord d'un cadran, appui continu tant que le doigt reste posé ; ailleurs, clic droit. Avec un HamRadioLink plus ancien, l'application envoie un simple clic droit. (3) **Touche MÉMOIRES** (Yaesu, Icom, Kenwood) : liste des mémoires du poste, boutons **Charger** (double clic), **Modifier**, **Nouvelle**, **Supprimer**, et **Enregistrer / Restaurer une configuration** ; chaque écriture est relue pour vérification. (4) **Égaliseur d'émission** : liste de préréglages (clic droit : renommer, supprimer). (5) **FTX-1** : corrections de la face (modes, FT8/FT4, MODE SUB par clic droit, VOX par clic droit = micro / data). Non essayé sur poste réel, ni avec un vrai compte DDNS ni en 4G. **Aussi dans la 1.47 :** bouton **Supprimer** dans la fenêtre des mémoires (le canal est vidé puis relu pour vérifier) ; **ampli BF** de l'écoute sur le PC (clic droit sur le bouton de volume > « Ampli BF », 0 à +20 dB par 5 dB, limiteur doux, mémorisé par poste) ; **waterfall** à la manière de l'IC-7760 sur tous les postes à spectre (graduation en dB, heure UTC qui défile, bande passante d'émission, survol à la souris, touches PICS / PLAN / MOY / DÉFIL. / HOLD / EFFACER / ZOOM / PALETTE) ; **Xiegu G90** : face refaite (touches d'alimentation de même largeur, vumètres S / Po / Swr à barres à droite de l'aiguille, touche FIL, cases VFO A / VFO B fixes avec clic pour activer et mode mémorisé par VFO, modes DATA-U / DATA-L / WFM, TUNE sous PAS, bande passante d'émission selon FIL1 / 2 / 3 et le mode). Plusieurs commandes du G90 ne sont pas confirmées sur le poste (lecture de l'autre VFO 25 01, mode données 26 00, filtre FIL, WFM).
- **Faces refaites, spectre et waterfall, IC-7760 (1.46)** : face avant refaite d'après le manuel de chaque poste, rangée en un rectangle plein qui occupe toute la fenêtre ; **spectre et waterfall** des Icom (CI-V 27 00 par l'USB, IC-7300 / 7610 / 9700 / 905 / 705 / 7850 / 7851) et des Xiegu G90 / X6100 (sortie I/Q + carte son) avec clic droit complet, niveau du bruit au clic soutenu, étendue à la molette, fenêtre détachée ; IC-7760 intégré sous le bandeau commun ; menus du poste (export / import TXT) ; journal à cadre gris métal ; X6200 : DATA, filtres, VFO A / B ; FTX-1 en VHF / UHF. *Aucun essai sur poste réel pour cette version.*
- **Nettoyer « Incoming » QRZ.com + loupe mot entier (1.19)** : Outils > Nettoyer « Incoming » (rejet des vieilles demandes), recherche de texte cellule par cellule, fenêtres sur l écran du journal.
- **World Radio League QSO par QSO (1.18)** : envoi via `POST /v1/contacts` (plus de limite de 20 imports par jour), doublons comptés « déjà présents », fenêtre d envoi plus précise.
- **S-mètre à aiguille complet (1.17)** : ligne jaune Po / SWR / S sous l'aiguille, S du récepteur secondaire + mini-barregraphe dans la case SUB (FT-2000, FTdx5000, FTdx101, FTdx9000, TS-2000), échelle Po 0 → puissance max avec aiguille en watts, Vdd 50 V à 200 W ; liaison SDRLink sans blocage ; plein écran au premier démarrage, taille mémorisée ; journal CAT limité à 24 h ; RST 59+5 … 59+55.
- **Commentaire sur plusieurs lignes (1.16)** : la colonne Commentaire du journal passe à la ligne (jamais au milieu d'un mot), la ligne s'agrandit ; ↔ limite à ~70 caractères.
- **Moniteur CAT** et **journal des commandes** (un fichier par jour, purgé, envoyable pour diagnostiquer).
- **IC-7760** : fenêtre complète reprise d'[IC7760Link](https://github.com/F5pbgLudovic/IC7760Link).

**Liaisons (accès complet seulement)**
- **Port COM** (CAT / CI-V direct), **CAT sur TCP**, **poste virtuel** (simulateur strict) et **TCI** (ExpertSDR3 / SunSDR, Thetis : « Poste commandé en TCI »). Hamlib, OmniRig et FLRig (jeu de commandes réduit) ne sont volontairement pas proposés.
- **Plusieurs postes en même temps** : une coche par poste ouvert (fond vert = connecté, vert vif = sélectionné), affichage scindé côte à côte ou l'un sous l'autre, **connexion automatique** par clic droit sur CONNECTER, boutons de postes mémorisés avec leurs réglages de liaison (clic droit = retirer).
- **Partage du poste** (bouton *Partage*, réglé **poste par poste**) : port COM virtuel (paire **com0com**, installée / créée / supprimée au besoin, états des paires affichés) et / ou serveur TCP pour qu'OmniRig, un logiciel de log ou WSJT-X pilotent le même poste en même temps, sans filtre.
- **Serveur de commande IP** (bouton *Serveur*, port 7809, un second serveur possible pour un second poste) : WSJT-X, JTDX, JS8Call, SDRLink… pilotent le poste choisi, quel que soit son modèle (fréquence A / B, mode, PTT, split, volume).

**Postes** : liste triée par ordre alphabétique (125), dont les anciens Yaesu à protocole binaire (d'après Hamlib, sans manuel vérifié).

- **Autotest** (`--selftest`) : plus de 159 000 vérifications sur le simulateur, dont une liaison CI-V testée octet par octet, le partage, le serveur de commande et TCI.

## Télécharger

**[Télécharger la dernière version](https://github.com/F5pbgLudovic/HamRadioLink/releases/latest)** (`HamRadioLink-X.Y.zip`). Extrayez le zip dans un dossier puis lancez `HamRadioLink.exe`. Les réglages sont mémorisés dans le dossier `data` à côté de l'exe.

## Mise en route

1. **Sans poste** : menu *Poste* → votre modèle ; *Liaison* → « Poste virtuel (simulateur) » → **CONNECTER**.
2. **Avec le poste** : branchez le câble CAT / USB, choisissez *Port COM*, la vitesse réglée dans le poste, puis **CONNECTER**. Pour un Icom, vérifiez l'adresse CI-V (case « Adresse CI-V »).

Le mode d'emploi complet est dans **[AIDE.md](AIDE.md)** (English: **[HELP.md](HELP.md)**) ; les détails techniques et la vérification dans **[LISEZMOI.md](LISEZMOI.md)** ; la liste de toutes les commandes envoyées dans [doc/commandes-CAT.txt](doc/commandes-CAT.txt).

## État du projet — à lire

Tout a été développé et vérifié contre un **poste virtuel**. Des commandes du **FT-2000** et du **FTdx10** ont été essayées sur de vrais postes ; **le reste n'a jamais été essayé sur du matériel réel**.
- Pour les **8 Icom** dont le manuel CI-V est analysé (IC-7000, 7100, 7300, 7300MK2, 7410, 7610, 7760, 9700) et les Yaesu / Kenwood TS-480 / TS-890, chaque touche est contrôlée contre le catalogue du manuel.
- Pour **tous les autres postes**, la face avant et les commandes suivent la famille du modèle : **à vérifier sur le poste**. Tout se corrige par clic droit en vue config.
- **Testez l'émission sur charge fictive, à faible puissance.**

Les retours sont les bienvenus : ouvrez une [issue](https://github.com/F5pbgLudovic/HamRadioLink/issues) avec le modèle, la liaison et un extrait du Moniteur CAT.

## Compiler

```
powershell -ExecutionPolicy Bypass -File build.ps1
```

Utilise le compilateur .NET Framework 4 fourni avec Windows (C# 5) : rien à installer. Résultat dans `dist\HamRadioLink.exe` ; l'exe précédent est renommé `HamRadioLink-<version>.exe`.

## Licence

[GPL v3](LICENSE). Projet indépendant, **non affilié** à Yaesu, Icom, Kenwood, Elecraft ni Xiegu ; ces noms sont des marques de leurs propriétaires. Voir [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

73 de F5PBG

---

<a name="english"></a>
# HamRadioLink — by F5PBG, 2026

**HamRadioLink** is a Windows remote control for amateur radio transceivers. It draws the radio's **front panel** on screen and drives the rig over **CAT** (Yaesu, Kenwood, Elecraft) or **CI-V** (Icom, Xiegu). Portable: a single `HamRadioLink.exe`, no installer, no third-party library.

**Supported rigs (125, list sorted alphabetically)**: Yaesu FT-817/818/857/897/847/650 (5-byte binary protocol, basic command set); older Yaesu FT-100, FT-600, FT-736R, FT-747GX, FT-757GX/GXII, FT-767GX, FT-840/890/900/920, FT-990, FT-1000/D/MP/Mark-V (block-status protocols from Hamlib, frequency / mode / PTT only, no manual checked); Yaesu FT-2000, FTdx5000, FTdx10, FT-450D, FT-710, FT-891, FT-950, FT-991A, FTdx101D/MP, FTdx3000, FTdx1200, FTdx9000, FTX-1; **55 Icom** models (IC-7000 … IC-7851, IC-705/905/9700, IC-706, IC-746, IC-756, IC-775 and older 7xx series); Xiegu G90, X108G, X5105, X6100, X6200; **22 Kenwood** models (TS-480, TS-890, TS-590, TS-990, TS-2000 … TS-811); Elecraft K4, K3/K3S, KX3, KX2, K2. *Not yet:* other binary-protocol Yaesu radios (FT-847, FT-990/1000, FT-100…).

**Highlights**

*Front panel and settings*
- Faithful front panel per model (dual receivers, meters bar ↔ needle by right-click, knobs, tuning wheel).
- **Layout editor** ("vue config"): move and resize everything, Apply / Undo / Reset. **Right-click any control** to see and edit its CAT / CI-V command; **Add** builds new controls from the selected radio's own command catalogue.
- **Settings ⚙**: interface colours (active-key background, lock veil, green / red connection button), veil level, mouse wheel, meters, **reset of every lock**, **command log**, manual command. **Export / import ⇅** of settings, layouts and radio settings.
- **Export / import ⇅ by parts**: program and layouts, radio settings, radio internal menu (6 Yaesu); **many radios' commands checked against the official CAT manuals** (Yaesu, Kenwood, Icom).
- **Locks** by right-click on any control (a single key of a mode / band row) and a **Lock key** that blocks the whole program.
- **PTT key** green at rest, red when transmitting; **right-click = TX safety timeout** (up to 30 min, countdown, automatic cut); **PC microphone to the rig**: the same menu sends the chosen microphone to the sound card connected to the radio (also in Settings ⚙). **TUNE button** (1500 Hz tone on the radio sound card, PTT or VOX, colours and duration in Settings ⚙).
- **Traffic log (LOG button, 1.0)**: MariaDB database of your choice or embedded, ADIF import / sharing of an existing database, **QSOs from WSJT-X received automatically** (ports set in Settings ⚙), distance computed for every contact, **DX Cluster** (band scale with VFO A / B cursors, click a callsign to tune the radio, sound alerts), **28 themes** with customisable colours. Keep an ADIF backup.
- **Online logs and receive audio (1.7)**: upload to QRZ.com, Club Log (token), HRDLog.net, QRZCQ.com, HamQTH, World Radio League, eQSL and LoTW; "send to all" window with a start date; **automatic sending** of new contacts (instant, 30 min, 1 h, 2 h or at log close; resumes after a crash); alerts button (link lost, SWR alarm, time-stamped, kept 7 days); log search (magnifier), draggable columns; **radio receive audio on the PC** (right-click the AF knob) with an option to mute the radio speaker.
- **FTdx10 menu and S-meter (1.8)**: MENU key (the radio's full menu in a window), microphone equalizer, NB / DNR / VOX / NOTCH by right-click, independent CLAR RX and TX, **big needle S-meter** (FTdx10, FT-2000, can be added to any radio), SWR calibration for every radio, no command before the radio has been fully read at startup, pre-FT8 state restored; log: RST by mode, database backup and restore, "do not send comments" option.
- **10-band audio equalizer (1.9, noise gate 1.10, 50 Hz à 10 kHz 1.11)**: on the PC, for transmit (with noise gate, compressor / limiter, right-click PTT) and receive (right-click the AF volume), live curve and presets.
- **Themes, azimuth, rotor (1.14)**: 115 themes sorted brightest to darkest, create / export / import themes, azimuth in the Add window, **Rotor** menu (40+ Yaesu, WiMo… models, GS-232 / Hy-Gain / SPID / Easycomm / network, calibration), end time following the PC clock, FT-2000: menus re-read continuously + EXT-GND PA button.
- **Duplicates (1.15)**: logbook Tools > **Check duplicates**: clickable report (one line per duplicate, ±120 s, same callsign and band), deletion only after your approval, missing fields copied onto the kept contact.
- **HRD DDE server for HDSDR + hide a log (1.20 to 1.45)**: HDSDR follows and tunes the radio over DDE (box in Server); View > hide log X; VFO B mode in the command server; FT-2000 MD03/MD07 like the CW key; non-blocking update download (1.23); left click on a volume knob = mute, FTdx10 scope LEVEL + SCOPE and ALC/VDD needles, non-blocking calibration (1.24); window shrinkable down to 220 px, proportions kept (1.25); FT-2000 TUNE switches EXT-GND PA off while transmitting (1.26); FT8/FT4 key, needle S-meter on almost every radio, front panels reviewed against the CAT manuals (1.27); logbook selection kept after a send, cluster band-activity bar graphs (1.28); no slowdown when resizing the Comment column (1.29); brushed-steel look for the FT-991A DF5DP, per-radio option (1.30); refined keys and dial, FT8/FT4 kept after restart (1.31); ROS measurement, Bluetooth interface management, VOX source, FT8/FT4 IP command (1.32); black title bar, adjustable (1.33); remote control (1.34 to 1.37): Android app [PhoneHamRadioLink](https://github.com/F5pbgLudovic/PhoneHamRadioLink) and Windows program [WebHamRadioLink](https://github.com/F5pbgLudovic/WebHamRadioLink), TLS link for the Internet, optional user name; send report clickable on errors, hideable log "+" button, TXT export / import of the radio menus (1.39); Bluetooth management that never blocks (automatic reset on link loss, adjustable audible alert), windows reopen on the application's screen (1.40).
- **1.47 (4G remote, memories, equaliser)**: (1) **Access from 4G**: Serveur > "Télécommande Android" > **DDNS** block: box "keep my host name updated", service of your choice (No-IP, Dynu, FreeDNS, DuckDNS, ChangeIP, DynDNS), host name, user name and password (DuckDNS: the token goes in "Password"), "Update now" button. HamRadioLink reads its public address every 5 minutes and contacts the service only when it changes (and at least every 7 days, so the name is not deleted). On the router: forward the remote-control port (7820 by default) to the PC. If the service refuses the credentials, retries stop (to avoid a locked account); with No-IP two-factor authentication, use the host name's DDNS credentials. The computer's IP address is shown next to "Activer le serveur de commande". (2) **Phone long press** (PhoneHamRadioLink 1.05 app): on a dial's tuning arrow, continuous press as long as the finger stays down; elsewhere, right click. With an older HamRadioLink the app sends a plain right click. (3) **MEMORIES key** (Yaesu, Icom, Kenwood): list of the radio's memories, buttons **Load** (double click), **Edit**, **New**, **Delete**, and **Save / Restore a configuration**; every write is read back to check it. (4) **Transmit equaliser**: list of presets (right click: rename, delete). (5) **FTX-1**: panel fixes (modes, FT8/FT4, MODE SUB by right click, VOX by right click = mic / data). Not tried on a real radio, with a real DDNS account or over 4G. **Also in 1.47:** **Delete** button in the memory window (the channel is cleared then read back to check); **AF amplifier** for listening on the PC (right-click the volume knob > "Ampli BF", 0 to +20 dB in 5 dB steps, soft limiter, saved per radio); **waterfall** in the style of the IC-7760 on every radio with a spectrum (dB scale, scrolling UTC time, transmit bandwidth, mouse hover, PICS / PLAN / MOY / DÉFIL. / HOLD / EFFACER / ZOOM / PALETTE keys); **Xiegu G90**: redesigned face (power keys of equal width, S / Po / Swr bar meters to the right of the needle, FIL key, fixed VFO A / VFO B boxes with click-to-select and a mode remembered per VFO, DATA-U / DATA-L / WFM modes, TUNE under STEP, transmit bandwidth following FIL1 / 2 / 3 and the mode). Several G90 commands are not confirmed on the radio (other-VFO read 25 01, data mode 26 00, FIL filter, WFM).
- **Redone panels, spectrum and waterfall, IC-7760 (1.46)**: front panel redone from each radio's manual and tiled into a full rectangle filling the whole window; **spectrum and waterfall** for the Icoms (CI-V 27 00 over USB, IC-7300 / 7610 / 9700 / 905 / 705 / 7850 / 7851) and the Xiegu G90 / X6100 (I/Q output + sound card) with a full right-click menu, noise level on a long press, span on the wheel, detached window; IC-7760 embedded under the common banner; radio menus (TXT export / import); log with a metal-grey frame; X6200: DATA, filters, VFO A / B; FTX-1 on VHF / UHF. *No test on a real radio for this version.*
- **Clean QRZ.com "Incoming" + whole-word search (1.19)**: Tools > Clean "Incoming" (rejects old requests), cell-by-cell text search, windows open on the logbook's screen.
- **World Radio League one QSO at a time (1.18)**: upload via `POST /v1/contacts` (no more 20-imports-per-day limit), duplicates counted as "already present", more accurate send window.
- **Complete needle S-meter (1.17)**: yellow Po / SWR / S line under the needle, sub-receiver S + mini bargraph in the SUB box (FT-2000, FTdx5000, FTdx101, FTdx9000, TS-2000), Po scale 0 → max power with needle in watts, Vdd 50 V at 200 W; SDRLink link without blocking; full screen on first start, size remembered; CAT log limited to 24 h; RST 59+5 … 59+55.
- **Multi-line comments (1.16)**: the logbook Comment column wraps (never inside a word) and the row grows; ↔ limits it to ~70 characters.
- **CAT monitor** and a **command log** (one file per day, purged, can be sent to diagnose a problem).
- **IC-7760**: full window taken from [IC7760Link](https://github.com/F5pbgLudovic/IC7760Link).

*Links (full command access only)*
- **COM port** (direct CAT / CI-V), **CAT over TCP**, a strict **virtual radio** and **TCI** (ExpertSDR3 / SunSDR, Thetis: "Poste commandé en TCI"). Hamlib / OmniRig / FLRig (reduced command set) are deliberately not offered.
- **Several radios at once**: one tick per open radio (green background = connected, bright green = selected), split display side by side or stacked, **automatic connection** by right-clicking CONNECT, radio buttons remembered with their link settings (right-click = remove).
- **Radio sharing** (*Partage* button, set **radio by radio**): virtual COM port (**com0com** pair, installed / created / deleted on demand, pair states shown) and / or a TCP server, so OmniRig, a logger or WSJT-X can drive the same radio at the same time, unfiltered.
- **IP command server** (*Serveur* button, port 7809, a second server for a second radio): WSJT-X, JTDX, JS8Call, SDRLink… drive the selected radio whatever its model (VFO A / B frequency, mode, PTT, split, volume).

**Rigs**: list sorted alphabetically (125), including the older binary-protocol Yaesu models (from Hamlib, no manual checked).

Built-in self-test (`--selftest`): more than 159,000 checks against the simulator, including a byte-by-byte CI-V link, sharing, the command server and TCI.

**Download**: [latest release](https://github.com/F5pbgLudovic/HamRadioLink/releases/latest), extract and run `HamRadioLink.exe`. User guide: [HELP.md](HELP.md) (English), [AIDE.md](AIDE.md) (French).

**Status**: everything was developed and tested against a virtual radio; only some FT-2000 / FTdx10 commands were tried on real rigs. Command sets are checked against the manuals for the Icom IC-7000/7100/7300/7300MK2/7410/7610/7760/9700, Yaesu and Kenwood TS-480/TS-890; all other models follow their family and **need checking on the real radio**. Test transmit on a dummy load at low power. Feedback welcome via [issues](https://github.com/F5pbgLudovic/HamRadioLink/issues).

**Build**: `powershell -ExecutionPolicy Bypass -File build.ps1` (uses the .NET Framework compiler shipped with Windows).

Licence: GPL v3. Independent project, not affiliated with Yaesu, Icom, Kenwood, Elecraft or Xiegu.

73 de F5PBG

