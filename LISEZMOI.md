# HamRadioLink 2.57 — télécommande de postes radio

Programme Windows portable (un seul .exe, rien à installer) qui reproduit la face avant d'un poste radio et le pilote par CAT, comme si on était devant.
Projet indépendant : il ne dépend d aucun autre logiciel de pilotage de poste.
Télécommande à distance (Serveur > Télécommande Android) : application Android [PhoneHamRadioLink](https://github.com/F5pbgLudovic/PhoneHamRadioLink) et programme Windows [WebHamRadioLink](https://github.com/F5pbgLudovic/WebHamRadioLink), en réseau local ou par Internet chiffré (TLS).
Postes disponibles : **Yaesu** FT-2000, FTdx5000 (face avant complète), FTdx10, FT-450D, FT-710, FT-891, FT-950, FT-991A, FTdx101D/MP, FTdx3000 et **Kenwood** TS-480HX/SAT, TS-890S. Voir plus bas pour les Icom, Xiegu, Kenwood, Elecraft et les anciens Yaesu. Un **journal de trafic** est intégré (bouton LOG, voir `AIDE.md`).

Nouveauté 2.57 : clic droit sur le bouton Contest, cadre « Couleurs du bouton » : vous choisissez son arrière-plan et son texte, au repos et pendant « Prio Phone ». Détail : CHANGELOG.md.

Nouveauté 2.56 : tant que le bouton Contest est rouge, l'émission reste sur le second VFO et le VOX coupé, même avec la touche FT8/FT4 allumée. « Prio Phone » arrête aussi l'émission et les appels automatiques du logiciel FT8 relié, et les remet au second clic. Détail : CHANGELOG.md.

Nouveauté 2.55 : bouton « Contest » dans le menu du journal, après Aide. Il affiche un petit bouton toujours au premier plan : un clic, il passe en rouge (« Prio Phone »), coupe le son MAIN, met le SUB à 20 %, émet sur le second VFO et coupe le VOX ; un second clic remet tout comme avant. Clic droit : choisir ses actions. Désactivé d'origine, essayé avec des postes simulés. Mode d'emploi : AIDE.md, section 4 sexies. Détail : CHANGELOG.md.

Nouveauté 2.54 : sur l'IC-7760, la touche MIC SET (zone Émission) choisit la source du micro : MIC, USB, LINE-IN, ACC ou LAN (essayé avec un poste simulé). Mode d'emploi : AIDE.md, section 2. Détail : CHANGELOG.md.

Nouveauté 2.53 : un clic sur un spot du cluster règle le VFO utilisé, celui que le poste écoute, et le journal propose sa fréquence et son mode. L'aide (bouton « ? ») tient dans l'écran, avec une barre de défilement, une croix et un bouton « Fermer ». Mode d'emploi : AIDE.md, sections 3 et 4 sexies. Détail : CHANGELOG.md.

Nouveauté 2.52 : un clic dans la fenêtre du VFO B le choisit, et la molette d'accord le règle, sur tous les postes qui montrent deux VFO ; le cadre jaune montre le VFO réglé (essayé avec des postes simulés). Mode d'emploi : AIDE.md, section 3. Détail : CHANGELOG.md.

Nouveauté 2.51 : un logiciel FT8 relié à HamRadioLink ne se déconnecte plus quand le poste passe en USB-D, et une alerte dit quoi choisir s'il est mal réglé. IC-7760 et TS-890S par le réseau : TUNE part par le réseau, et un seul câble audio virtuel suffit pour le FT8 (essayé avec des postes simulés, pas encore sur un vrai). Mode d'emploi : AIDE.md, section 2. Détail : CHANGELOG.md.

Nouveauté 2.50 : voix activée, en français, le journal se dit dans un bon français : pays, sigles, langues, thèmes. Mode d'emploi : AIDE.md, section 3 bis. Détail : CHANGELOG.md.

Nouveauté 2.49 : IC-7760 et TS-890S par le réseau : le micro du PC arrive au poste et un court arrêt du réseau ne coupe plus l'écoute (essayé avec des postes simulés, pas encore sur un vrai). Toutes les cartes son se choisissent dans Paramètres > Cartes son, avec l'état du son en tête. Mode d'emploi : AIDE.md, section 2. Détail : CHANGELOG.md.

Nouveauté 2.48 : voix activée, l'ampli se fait entendre partout, même fenêtre fermée ; tout le bandeau de la fenêtre principale se règle au clavier ; NVDA ou JAWS se tait pendant que HamRadioLink parle ; dans le journal, le tri par colonne se fait au clavier. Mode d'emploi : AIDE.md, section 3 bis. Détail : CHANGELOG.md.

Nouveauté 2.47 : voix activée, dans les fenêtres autres que la principale, deux appuis rapides sur + valident, Échap ferme aussi le journal, l'ampli et le spectre, et les ordres parlés connaissent les boutons et les menus du journal (« aller sur supprimer », « ajouter », « statistiques »). Mode d'emploi : AIDE.md, section 3 bis. Détail : CHANGELOG.md.

Nouveauté 2.46 : voix activée, Tab, ², + et − marchent aussi dans le journal, la fiche de contact, le cluster, les mémoires, la mesure du ROS, les menus, les égaliseurs, l'ampli et les Paramètres ; F11 lit toute la fenêtre et la touche Menu remplace le clic droit. Mode d'emploi : AIDE.md, section 3 bis. Détail : CHANGELOG.md.

Nouveauté 2.45 : si le poste ne répond plus quand vous lâchez le PTT (câble CAT débranché, par exemple), l'ordre d'arrêt est gardé et part dès que le poste répond de nouveau. Détail : CHANGELOG.md.

Nouveauté 2.44 : une vraie voix, F5PBG, est fournie avec le programme, en français (Paramètres > Voix, langue « Français », voix « F5PBG »). Rien à installer, pas besoin d'Internet. Mode d'emploi : AIDE.md, section 3 bis. Détail : CHANGELOG.md.

Nouveauté 2.43 : l'ordre parlé « aller sur… » mène tout droit à une touche ou à une fenêtre (« aller sur le volume », « aller sur le journal ») ; « HamRadioLink » est dit pendant Alt + Tab, dès que sa fenêtre est choisie ; la touche ², au-dessus de Tab, revient à la touche précédente. Mode d'emploi : AIDE.md, section 3 bis. Détail : CHANGELOG.md.

Nouveauté 2.42 : la touche Ctrl de droite ouvre l'écoute des ordres parlés même quand une autre fenêtre est devant ; la voix dit « HamRadioLink » quand on arrive sur sa fenêtre avec Alt + Tab, et toujours les mégahertz de la fréquence. Mode d'emploi : AIDE.md, section 3 bis. Détail : CHANGELOG.md.

Nouveauté 2.41 : voix activée, la touche Tab passe d'une touche à la suivante, + et − la règlent, et chaque valeur est dite (AIDE.md, section 3 bis). Log de dépannage plus complet (Paramètres > Log de dépannage), démarrage environ 2,5 fois plus rapide, arrêt de l'émission plus sûr, réglages à l'abri d'une coupure de courant, journal entièrement en anglais et contacts gardés quand la base est arrêtée. Essayé sur poste virtuel seulement. Détail : CHANGELOG.md.

Nouveauté 2.40 : la voix en 20 langues (Paramètres > Voix) et les ordres parlés en 6 (Paramètres > Ordres parlés : français, anglais, allemand, espagnol, italien, portugais du Brésil). Voix enregistrée mot à mot : les mots s'enchaînent. Mode d'emploi : AIDE.md, section 3 bis. Détail : CHANGELOG.md.

Nouveauté 2.39 : HamRadioLink parle (Paramètres > Voix) et obéit à la voix (Paramètres > Ordres parlés : tenir la touche Ctrl de droite, parler, lâcher) ; les deux sont désactivés au départ, mode d'emploi dans AIDE.md, section 3 bis. Aussi : le voyant hors bande, l'ampli et la mesure ROS suivent le VFO en service, Xiegu G90 corrigé avec le VFO B, textes coupés corrigés. Détail : CHANGELOG.md.

Nouveauté 2.38 : journal, fenêtre Ajouter : dès 3 caractères, les indicatifs déjà contactés qui commencent ainsi sont proposés (un clic reprend l'indicatif) ; un contact FT8 reçu sans commentaire reprend le dernier commentaire écrit pour cet indicatif. Détail : CHANGELOG.md.

Nouveauté 2.37 : le serveur de commandes (IP, DDE, TCI) répond par le poste jumeau (face classique / Portable) quand le poste choisi n est plus connecté, et un poste déconnecté répond toujours « TX = 0 » (fini le « TX = 1 » fantôme vu par le logiciel client).

Nouveauté 2.36 : Paramètres > « Paramètres auto USB/LSB » (COMP / MIC EQ, DNR, CONT, DNF et bande passante d'émission réglés une fois au passage en USB/LSB, au changement de bande ou en recliquant sur USB/LSB), face FT-2000 réorganisée (NOTCH / CONTOUR échangés, DNR sous WIDTH), fermeture pendant le transfert du log en ligne avec progression et bouton Annuler. Détail : CHANGELOG.md.

Nouveauté 2.34 : Paramètres > Raccourcis : l opérateur associe lui-même une combinaison de touches à chaque commande (PTT en bascule ou maintenu, fréquence, Log, Serveur, touches du poste…), aucune fournie d office ; actifs quand HamRadioLink est la fenêtre active ; non essayé avec un vrai poste.

Nouveauté 2.32 : harmonie et symétrie de toutes les faces (espaces et tailles identiques, 0 écart d alignement), touches doublons masquées sur le FT-991A DF5DP.

Nouveauté 2.31 : bouton AF de l'IC-7760 = volume du son LAN sur le PC, nouvel essai de connexion automatique de l'ampli, alignement au pixel de toutes les faces, Paramètres > Log de dépannage (rapport exportable, 24 h), menu des Paramètres trié.

Nouveauté 2.29 : ampli Icom IC-PW2 par le réseau (panneau complet : ON/OFF, OPERATE, accord, niveau, entrée, antennes, vumètres ; essayé en simulation seulement), page des réglages élargie.
Nouveauté 2.28 : IC-7760 : audio par le LAN (détection automatique LAN / USB), touches ON/OFF, étalonnage des vumètres, touches de taille presque égale harmonisées dans toutes les faces, assistant MariaDB plus robuste ; non essayé sur un vrai poste.
Nouveauté 2.26 : envoi aux logs en ligne : la barre de progression se remplit quand il n'y a rien à envoyer (0 / 0) ; non essayé avec de vrais services.
Nouveauté 2.25 : IC-7760 : serveur de commandes, bouton Connecter et bouton Partage réparés (partage COM/TCP dans les deux sens), état de l'IC vu par TCI, ampli, gardes et téléphone, ANT 1 à 4 au démarrage (clic droit sur ANT) ; essayé en poste virtuel seulement.
Nouveauté 2.24 : IC-7760 : la vue config utilise les boutons du bandeau commun (Valider, Retour arrière, Retour avant, Réinit, Aligner, Aide) ; un bouton déplacé hors de son cadre passe dans le cadre dessous au lieu de disparaître ; essayé en poste virtuel seulement.
Nouveauté 2.23 : journal : envoi aux logs en ligne simultané (un fil par service) et ajout à l'envoi en cours (service terminé = il repart, nouvelle ligne si absent) ; Serveur : avertissement « TLS seulement » ; aide ACOM corrigée ; jamais essayé sur de vrais services en ligne.
Nouveauté 2.22 : IC-7760 : vue config (tout déplaçable), panneau de droite remplacé par un grand bouton PTT, Paramètres > Réglages complémentaires IC7760, vumètres à aiguille (puissance), journal ouvert sur l'écran du poste ; non essayé sur un vrai poste.
Nouveauté 2.21 : mise à jour automatique : plus de ports réseau bloqués au relancement (télécommande Android, serveur de commandes) ; non vérifié par une vraie mise à jour.
Nouveauté 2.20 : IC-7760 : plus de lecture en boucle des commandes d'antenne (12 00 à 12 03) qui renvoyaient le poste sur ANT2 ; à confirmer sur un vrai poste.
Nouveauté 2.19 : IC-7760 : bouton ANT (antennes 1 à 4), commandes CI-V relues dans le manuel officiel (PSK, scope, adresse B2, ANT RX I/O) ; non essayé sur un vrai poste.
Nouveauté 2.18 : plus de clignotement de la fréquence avec le clarifier (Yaesu) ; commandes CAT relues dans les manuels (FTX-1, Yaesu, Kenwood, Icom) ; IC-7760 : menu Liaison réduit et nouvelle liaison LAN Icom par câble réseau (non essayée sur un vrai poste).
Nouveauté 2.17 : fermeture pendant une sauvegarde du journal (le programme attend la fin, encart d'attente) ; partage par port COM virtuel sous Windows 11 (com0com autorisé en une question, non essayé en réel).
Nouveauté 2.16 : permutation classique / Portable plus fiable (plus d'essais de connexion, retour rapide géré).
Nouveauté 2.15 : ancienne base du journal retrouvée et récupérable, sauvegarde sans mysqldump, avertissement à l'étalonnage du ROS.
Nouveauté 2.14 : recherche d'un réglage dans les Paramètres, ROS moyenné avec diode à 1.
Nouveauté 2.13 : case pour couper l'écoute sur le PC pendant l'émission.
Nouveauté 2.12 : ampli BF de l'écoute sur le PC de 0 à +100 dB.

Nouveauté 2.11 : un poste « Portable » (face smartphone) pour tous les postes, touches alignées sur une grille (1 point d'écart), touche 5 = 5,357 MHz USB sans bande 5 MHz, passage classique ↔ Portable avec reconnexion automatique, et Paramètres > Heure de l'ordinateur (GPS FTX-1) : horloge Windows réglée sur celle du FTX-1 (FGPS-5), lancer en administrateur.
Nouveauté 2.10 : bouton ANT 1 / ANT 2 aussi sur le Yaesu FTX-1 classique (à droite de SPLIT), texte centré ; T-CALL 1750 Hz validé en émission réelle.
Nouveauté 2.09 : poste Yaesu FTX-1 Portable (face smartphone, touche ANT 1/2, touche T-CALL 1750 Hz) ; le bouton Poste du téléphone passe de FTX-1 à FTX-1 Portable.
Nouveauté 2.06 : fenêtre Mémoires en un clic et sans clignotement, port COM de chaque poste fixe, listes et menus déroulants de la télécommande dans l'image (PhoneHamRadioLink 1.13).
Nouveauté 2.05 : bouton Pivoter 90° et Aide en vue config, import d'un poste dans un nouveau poste (paysage ou portrait smartphone), le téléphone reçoit l'écran étroit dans la longueur. envoi simultané des nouveaux contacts pendant un export, et copie d'un poste (Export / import > Copier ce poste).

Nouveauté 2.02 : journal — clic droit « Sélectionner 4500 contacts vers le passé » ; Aide > Rechercher une rubrique (index des menus avec mots-clés, liste à la frappe). Détail : AIDE.md section « Nouveautés ».

Nouveauté 2.01 : Services en ligne — HamQSO (UDP, port personnel, après eQSL) ; télécommande Android qui réessaie si le port est encore tenu ; l'Edge du nettoyage QRZ ne garde plus les ports de HamRadioLink. Détail : AIDE.md section « Nouveautés ».

Nouveauté 2.00 : Services en ligne — Ajouter / Supprimer ses propres services (adresse, authentification, balises, colonne « nom sent » en option) avec ligne du bas toujours visible ; DX Cluster — pays choisis listés sur une ligne, fenêtre Tester élargie avec suppression et durée sans réponse ; cases RTS / DTR visibles et immédiates.

Nouveauté 1.99 : DX Cluster — configuration refaite (cluster actif, second cluster en simultané, deux secours, voyants, 10 clusters fournis, recherche de nouveaux clusters et test), filtre des spots par continent / pays de l'expéditeur, reconnexion des mêmes clusters au démarrage ; envoi en ligne : compte rendu des indicatifs rejetés.

Nouveauté 1.98 : menus détaillés (colonne « Signification » : FTdx101, FT-891, FT-710, FTdx1200, FTdx3000, FTX-1), touche FT8/FT4 (mode numérique sur VFO A, vérification des réglages toutes les x minutes, pas de LSB), limitation du TX BPF à 50-3000 (FT-2000), étalonnage Width / CONT de 50 Hz en 50 Hz, contour jaune du VFO sélectionné, fenêtres rouvertes à leur dernière taille et position.

Nouveauté 1.94 : égaliseur 10 bandes, 10 préréglages personnels nommés.

Nouveauté 1.93 : télécommande, toutes les fenêtres du programme (journal, réglages, boîtes de fichier et de message) visibles et commandables par un client.

Nouveauté 1.91 : Paramètres > Programmes au démarrage (programmes lancés avec HamRadioLink).

Nouveauté 1.90 : télécommande du journal (ouverture et saisie au clavier depuis un client).

Nouveauté 1.89 : télécommande, fenêtres annexes (ampli, moniteur CAT, menu, journal) pour les clients qui les demandent et résolution d'image adaptative.

Nouveauté 1.88 : FT-2000 (A/B et clic VFO = émission sur le VFO, touche BEACON, STOP voix), ampli ACOM (le modèle choisi fait foi), fenêtres de saisie non bloquantes. Détail : AIDE.md section « Nouveautés ».

Nouveauté 1.76 : journal — clic droit sur un contact > Envoyer sur le cluster, et bouton SPOT en bas (indicatif, fréquence en kHz, commentaire).

Nouveauté 1.75 : clic droit sur KY 1-5 / VOIX 1-5 = description de 10 caractères sous le nom de la touche (exportée avec le poste).

Nouveauté 1.74 : face FTdx10 — la touche FT8/FT4... ne recouvre plus la dernière case des modes.

Nouveauté 1.73 : paire com0com — les numéros de ports que Windows garde réservés (« already logged as in use ») ne sont plus proposés, message clair sinon.

Nouveauté 1.72 : les raccourcis du bureau / menu Démarrer qui visent un ancien HamRadioLink*.exe du dossier sont remis sur le programme en cours (plus de raccourci cassé après une mise à jour). La mise à jour garde le nom du fichier : la version vraie est celle du bandeau ; nommez le programme HamRadioLink.exe.

Nouveauté 1.71 : serveur de commande — touche MONI (pour SDRLink) et option « Commandes étendues » (touches et curseurs ordinaires par leur identifiant, désactivée par défaut, sans émission / tuner / ampli / puissance / menus) ; infobulle du journal traduite en 22 langues.

Nouveauté 1.69 : journal — bouton « mise à jour » de « Start » au format Windows classique (icône Actualiser) ; la fenêtre du journal s'accroche comme les autres fenêtres Windows (bord haut = plein écran, côtés = moitié).

Nouveauté 1.68 : bandeau remonté en haut, cases des radios alignées sur deux rangées, icônes de scindement fixes, IC-7760 connecté conservé, face étirée en hauteur sur fenêtre maximisée, carré ↻ « heure en cours » dans le journal, aide « Code 52 » com0com.

Nouveauté 1.67 : FTdx5000 mis à jour (menu 112 APF WIDTH ajouté, menus suivants décalés de 1, table de 177 menus) ; « Poste » devient « Radio » dans le bandeau, boutons de radios ouverts à la ligne.

Nouveauté 1.66 : Kenwood TS-890S + liaison réseau KNS (CAT par le LAN, ou « CAT sur un port COM » : CAT sur le COM, LAN pour le waterfall et le son ; touche WATERFALL ; bouton « Réglages LAN » = compte, COM, son). 1.65 : poste FTdx5000 F9PK refait d'après le manuel (METER cliquable, boutons centraux, DIM au clic droit, CLASS-A avec avertissement, clic dans la zone d'un récepteur = sélection, menu FTdx5000 décrit, zone libre remplie, Lock potentiomètres, clic droit décalage FM / CTCSS). 1.64 : menu FTdx5000 complet, nouveau poste FTdx5000 F9PK (face avant à l'ancienne). 1.63 : correctif des afficheurs OLED II / III (croix rouge après un clic). 1.62 : FTdx5000, clic gauche sur les afficheurs OLED II et III = vue suivante (courbe, SHIFT / WIDTH, CONT / NOTCH / DNF).
Nouveauté 1.60 : retour du Rocket (CLAR plus doux, CLAR 0, 38400 8N1, bouton AF sur le PC, démarrage).
Nouveauté 1.59 : création / suppression d'une paire com0com corrigée, menus déroulants des numéros COM libres (≤ COM20 pour OmniRig).
Nouveauté 1.58 : nouveau poste Rocket (F5RCT, HF, base FT-817) ; fenêtres d'aide du débit et des bits d'arrêt (Paramètres > Fenêtres survolées).
Nouveauté 1.57 : vue config refaite (Ajouter guidé, voyants intelligents, groupes, Aligner sur référence, annuler / refaire partout) et clavier de fréquence à l'écran.
Nouveauté 1.56 : le potentiomètre VC-TUNE du FTdx101 ne saute plus au maximum puis au minimum quand on le déplace.
Nouveauté 1.55 : l'avertissement « Serveur de commande impossible » indique quel programme occupe le port.

Nouveauté 1.53 : plus d'avertissement « Serveur de commande impossible » au redémarrage après une mise à jour (nouvelles tentatives pendant 15 s).

Nouveauté 1.52 : FTdx101 : bouton PROC corrigé (valeurs du manuel CAT : PR02 / PR01), potentiomètre VC-TUNE gradué −81 / 0 / +81 (poste 8 à 169, milieu 84). Non confirmé sur le vrai poste.

Nouveauté 1.51 : suivi de bande de l'ampli ACOM corrigé (12 bandes du 500S, correction pas à pas d'après la plage renvoyée par l'ampli) ; FTdx101 : le potentiomètre VC-TUNE affiche la position 0 à 255 du poste et agit par pas relatifs ; le PTT de l'ampli passe par son entrée KEY IN (pas de commande série). Non confirmé sur le vrai matériel.

Nouveauté 1.50 : FTdx101 (VC-TUNE par récepteur, clic dans la fréquence = choix du VFO MAIN / SUB, la molette et l'émission suivent le VFO choisi) ; cadre « VFO » sur tous les postes ; Width SSB et Width CW étalonnables (CW par défaut 25 / 300 / 2000 Hz) ; valeurs Width et Shift masquées en AM / FM. Détail : CHANGELOG.md et AIDE.md.

Nouveauté 1.49 : un ampli par poste (réglages et sécurité propres à chaque poste de l'onglet ; le même ampli choisi sur un autre poste est désactivé sur le précédent, avec alerte ; option « Suivre la bande du poste ») ; sécurité de puissance de l'ampli (clic droit sur Ampli : Pmax, Pmax FT8/FT4, baisse de l'émetteur de 1 à la fois puis moitié de puissance avec alarme 1000 / 2000 Hz réglable, désactivée par défaut) ; six modèles ACOM (500S, 600S, 700S, 1200S, 1400S, 2020S) avec leurs échelles, panneau à 10 touches de bande pour le 1400S et le 2020S ; jamais essayés sur un vrai ampli autre que le 500S.
Nouveauté 1.48 : S-mètre à aiguille du FT-2000 sur tous les postes (barres derrière, clic droit pour basculer), boutons acier brossé par défaut, amplificateur ACOM 500S (touche Ampli sous Partage : clic gauche = panneau en 3 présentations, clic droit = gestion des amplis ; jamais essayé sur un vrai ampli), faces corrigées d'après les manuels (K2, IC-78, FTdx9000, TS-790, IC-706, IC-756, IC-910H, IC-970), molette du G90 sur le VFO actif, zone Mode du FTX-1 en touches identiques. Détail : CHANGELOG.md et AIDE.md.
Nouveauté 1.47 : accès à la télécommande depuis la 4G (mise à jour DDNS : No-IP, Dynu, FreeDNS, DuckDNS, ChangeIP, DynDNS), appui long du téléphone (flèche d'accord = appui continu, ailleurs clic droit), touche MÉMOIRES (Yaesu, Icom, Kenwood), préréglages de l'égaliseur d'émission, corrections FTX-1. Détail : CHANGELOG.md et AIDE.md. Aussi dans la 1.47 : bouton Supprimer dans la fenêtre des mémoires (le canal est vidé puis relu pour vérifier) ; ampli BF de l'écoute sur le PC (clic droit sur le bouton de volume > « Ampli BF », 0 à +20 dB par 5 dB, limiteur doux, mémorisé par poste) ; waterfall à la manière de l'IC-7760 sur tous les postes à spectre (graduation en dB, heure UTC qui défile, bande passante d'émission, survol à la souris, touches PICS / PLAN / MOY / DÉFIL. / HOLD / EFFACER / ZOOM / PALETTE) ; Xiegu G90 : face refaite (touches d'alimentation de même largeur, vumètres S / Po / Swr à barres à droite de l'aiguille, touche FIL, cases VFO A / VFO B fixes avec clic pour activer et mode mémorisé par VFO, modes DATA-U / DATA-L / WFM, TUNE sous PAS, bande passante d'émission selon FIL1 / 2 / 3 et le mode). Plusieurs commandes du G90 ne sont pas confirmées sur le poste (lecture de l'autre VFO 25 01, mode données 26 00, filtre FIL, WFM).

Nouveauté 1.46 : faces avant refaites d'après les manuels et rangées en un rectangle plein, spectre / waterfall des Icom (CI-V par l'USB, liaison à 115200 bauds) et des Xiegu G90 / X6100 (sortie I/Q + carte son), IC-7760 sous le bandeau commun. Détail : AIDE.md et CHANGELOG.md.

## Lancer
1. Double-clic sur `HamRadioLink.exe`.
2. Menu **Poste** : choisir le poste.
3. En haut à droite, **Liaison** : choisir l'interface, le port, puis **CONNECTER**.

| Interface | Usage |
|---|---|
| Port COM (CAT direct) | Le cas normal : port COM, vitesse, bits de stop, RTS, DTR. RTS est coché par défaut (certains postes n'écoutent le CAT que s'il est actif). |
| CAT sur TCP (brut) | Les mêmes commandes CAT dans une connexion réseau (serveur série-réseau, port COM déporté). |
| Poste virtuel (simulateur) | Simule le poste choisi en appliquant strictement les formats des manuels CAT. Pour essayer sans matériel. |

Pour que WSJT-X, JTDX, JS8Call ou SDRLink pilotent le poste de HamRadioLink, activez le bouton **Serveur** (serveur de commande IP, port 7809) et choisissez dans ce logiciel le type de poste qui se connecte à un serveur IP (adresse 127.0.0.1, port 7809). Hamlib, OmniRig et FLRig ne sont pas proposés : leur jeu de commandes est réduit. **TCI** l'est pour les logiciels SDR (poste « Poste commandé en TCI », liaison TCI, port 40001). Seules les liaisons qui transportent toutes les commandes du poste sont gardées. Pour qu'un autre logiciel (OmniRig, log, WSJT-X) pilote le même poste, utilisez le bouton **Partage** (port COM virtuel et / ou serveur TCP) : HamRadioLink vérifie que **com0com** est présent, propose de l'installer (installateur signé embarqué, installation silencieuse), ne liste que les paires libres, en crée une au besoin et indique le port à choisir dans l'autre logiciel.

### Réglages du poste
* **FT-2000** : câble CAT RS-232 (ou interface USB↔série). Vitesse = menu **027 CAT RATE** (4800 par défaut, 38400 recommandé). **029 CAT RTS** : ENABLE. Le programme affiche un avertissement si le poste répond avec un autre ID (`ID0251;` attendu).
* **FTdx5000** : prise CAT RS-232 (pas d'USB sur ce poste ; interface USB-série possible). Vitesse = menu **CAT RATE** (4800 d'usine), **CAT RTS** actif. `ID0362;` attendu. Même famille que le FT-2000 (deux récepteurs), avec ses différences : préampli IPO 1 / AMP 1 / AMP 2 / IPO 2, roofing 15 k / 6 k / 3 k / 600 / 300 Hz, antennes 1 à 4 + ANT RX, verrouillage et pas rapide par VFO, délais VOX / BK de 20 à 5000 ms (pas de 20), menus **104** (TX BPF), **114** (largeur du notch), **174** (VOX micro/data), VRF, CLASS-A et niveau, décalage FM et CTCSS. Pas de bande 5 MHz.
  **Face avant FTdx5000** : en haut, le **galvanomètre à aiguille** (S-mètre en réception, fonction choisie par METER en émission : COMP / ALC / PO / SWR / ID / VDD), l'**afficheur VFD** (fréquence VFO-A, S-mètres, **schéma de principe** ANT / ATT / FLT / IPO / R.FLT / AGC de chaque récepteur, voyants BUSY / TX / FAST / LOCK / NAR / NB / SPLIT / MEM / ANT RX) et les **trois petits afficheurs OLED** (SUB DISPLAY-I : fréquence VFO-B ; II et III : passe-bande FI des VFO-A et VFO-B avec SHIFT, WIDTH en Hz selon le mode, NOTCH, CONTOUR, APF, DNF). **Clic gauche sur l'afficheur II (VFO-A) ou III (VFO-B)** : change la vue, dans l'ordre courbe du passe-bande, puis SHIFT / WIDTH en chiffres, puis CONT (ou APF) / NOTCH / DNF en chiffres, puis retour à la courbe ; chaque afficheur est indépendant. En bas : VFO-A, accord / bandes / modes, VFO-B (ses propres AF / RF / SQL / NB / DNR / DNF / NOTCH / CONTOUR / ATT / IPO / R.FLT / AGC / ANT / VRF / SHIFT / WIDTH) et émission / CW. Les mesures d'émission (Po, SWR, ALC, COMP, Id, Vdd) sont lues pour l'aiguille et ne s'affichent en barres qu'en « vue config ».
* **FTdx10** : câble USB. Windows crée deux ports « Silicon Labs Dual CP210x » : utiliser le port **Enhanced** pour le CAT (le port Standard sert au PTT/CW). 38400 bauds par défaut (menu CAT RATE). `ID0761;` attendu.

## Les deux vues (menu **Vue**)
* **normal** : utilisation. Chaque bouton, potentiomètre ou affichage reproduit un organe de la face avant et envoie sa commande CAT. Potentiomètres : glisser verticalement, molette, double-clic = zéro (Maj = fin). Fréquence : clic en haut/bas d'un chiffre, molette, double-clic = saisie. Molette d'accord : glisser en rond ou molette, pas choisi dessous ; elle règle le VFO entouré de jaune (clic dans sa fenêtre pour le choisir). Flèches ← → ↑ ↓ : pas / 1 kHz. Échap coupe l'émission.
* **vue config** :
  * tous les éléments se **déplacent à la souris** (le coin bas-droit change la taille). Un déplacement n est **enregistré que par « Valider »** ; **« Retour arrière »** annule le dernier déplacement (autant de fois que nécessaire) ; **« Réinit »** remet **tout** par défaut comme à l installation (positions, tailles et commandes CAT modifiées, après confirmation). En quittant la vue config, changeant de poste ou fermant avec des déplacements non validés, le programme demande : valider, abandonner ou rester ;
  * **clic droit** sur un élément : fenêtre avec la **commande CAT visible** (envoi, lecture, format de réponse, valeurs d'un choix, min/max d'un curseur). On peut tout modifier. Le bouton **Défaut** remet les valeurs d'origine. **Tester la lecture** envoie la lecture au poste et affiche la réponse ; la zone « Essai » vérifie qu'une réponse collée correspond au format ;
  * une pastille verte marque un élément dont la commande a été modifiée ; l'infobulle montre SET et READ.

Gabarits d'envoi : `{v}` valeur · `{v:3}` sur 3 chiffres · `{v:+4}` signe + 4 chiffres · `{p:RU:4:;}` / `{n:RD:4:;}` texte + 4 chiffres selon le signe · `{wait:1000}` pause en ms.
Format de réponse : expression régulière ; le groupe `v` est la valeur de l'élément, tout autre groupe nommé comme un élément (ex. `fa`, `md0`, `clarrx`) met aussi cet élément à jour (utilisé par `IF;`).
Fichiers personnels dans le dossier `data` : `<poste>.cat.ini` (commandes modifiées), `<poste>.layout.ini` (positions). Les supprimer = tout remettre par défaut.

**Moniteur CAT** : tous les échanges, plus une zone pour envoyer une commande à la main (le `;` est ajouté).

## Ce qui est lu et écrit
Fréquences A/B (clic sur le chiffre, molette, clavier), modes A/B, S-mètre, mesures émission (Po, SWR, ALC, COMP, Id, Vdd), PTT/MOX/VOX/TUNE, ATT/IPO/AGC/roofing, NB/DNR/DNF/NOTCH/CONTOUR/APF/SHIFT/WIDTH, CLAR (lu avec `IF;`), SPLIT/TXW/V-M/A-B, bandes, AF/RF/SQL, MIC/puissance/PROC/MONI/VOX, manip CW (keyer, vitesse, hauteur, mémoires KY, délais), mémoires vocales, commutateur METER. FT-2000 en plus : sub-récepteur complet (AF, RF, SQL, AGC, NB, NAR), réception dual, antenne, DIM, FAST, menus 085/094/148.
La liste exacte de toutes les commandes envoyées : `commandes-CAT.txt` (fabriqué par `HamRadioLink.exe --dump=fichier.txt`).
**Pas de spectre ni de cascade** : ces postes ne les envoient pas par CAT (FTdx10 : seulement via SCU-LAN10).

## Vérification (faite sans le poste)
`HamRadioLink.exe --selftest=rapport.txt` : **175 242 vérifications, toutes réussies** :
* chaque commande de chaque élément, avec chaque valeur (min / milieu / max, chaque choix, on/off), envoyée à un **poste simulé strict** écrit d'après les tableaux des manuels (nombre exact de chiffres, bornes, pas) : aucune commande refusée par `?;`, relecture identique à l'envoi ;
* le simulateur refuse bien les mauvais formats (FA sur 8 chiffres refusé par le FTdx10, sur 9 par le FT-2000, IS hors pas, ST/CF absents du FT-2000...) ;
* réponses → état (dont `IF;` : fréquence, mode, CLAR, V/M), réponses coupées en deux, alias (AGC AUTO = 4/5/6) ;
* session complète par la vraie chaîne (thread, retenue, rafale de potentiomètre, PTT, suivi d'un changement fait sur le poste, allumage PS1 deux fois avec pause) ;
* lecture refusée 3 fois = abandonnée sans bloquer le reste ; personnalisation, Défaut, positions ; fenêtre d'édition ouverte pour les 212 éléments ; partage du poste (texte, CI-V, 5 octets) avec un client TCP pendant que HamRadioLink interroge le poste ; anciens Yaesu à bloc d'état sur le fil simulé ; aucun élément ne se chevauche ni ne sort de la fenêtre.

### Sources croisées pour le FT-2000 et le FTdx10
1. Manuels CAT officiels : `FT-2000_CAT_Operation_reference_book` (EH025H121) et `FTDX10_CAT_OM_ENG_2308-F`.
2. Essais faits auparavant sur de vrais FT-2000 et FTdx10 (écriture, relecture, retour). Quand manuel et essai réel divergent, c est l essai réel qui a été retenu et la note est dans l éditeur (clic droit) :
   * FTdx10 **PROC** : le manuel dit `PR0` + 1 = OFF / 2 = ON, l'essai réel a validé `PR01` = marche, `PR00` = arrêt ;
   * FT-2000 **puissance** : le manuel imprime `PC` 000-255, l'essai réel 5-100 W ;
   * FT-2000 **SHIFT** : pas de 20 Hz ; FTdx10 **délais VOX/BK** : 2 chiffres (00-33 / 00-30) alors que le manuel en imprime 4 ;
   * FT-2000 **menus EX** 085 (TX BPF), 094 (largeur du notch), 148 (VOX micro/data) : numéros issus de l'essai réel.
3. Les valeurs de menus EX confirmées par l utilisateur sur son FT-2000 (NB 00/01/02, RA, EX085, EX094...).

### Pas encore vérifié sur le matériel
Seuls le FT-2000 et le FTdx10 ont été essayés par l'auteur sur de vrais postes ; tout le reste l'a été sur le simulateur seulement. Points à regarder en premier sur le poste, tous modifiables par clic droit :
* FTdx5000 (tout vient du manuel CAT EH036H121, rien n'est essayé sur le vrai poste) : menus EX104 / EX115 / EX175 (numérotation du poste mis à jour, menu 112 ajouté), VRF (`VF0` + ON/OFF + `+0`), CLASS-A (`CA0`), roofing 600 / 300 Hz (l'envoi et la réponse n'ont pas la même table), puissance `PC` (le manuel imprime 000-255 ; 5-100 conservé comme sur le FT-2000), verrouillage `LK` (réponse 4 à 7) ;
* FTdx10 : filtre de roofing `RF0` (valeurs 1/2/4/5, le manuel est ambigu), commutateur `MS` (METER), délais `VD`/`SD`, tuner (`AC002`), allumage `PS1;` (deux envois à 1,1 s d'écart — RS-232 : impossible, USB seulement) ;
* FT-2000 : lecture de `BP`, `CO`, `NB` (le manuel est contradictoire sur « lecture possible ») ; une lecture refusée 3 fois est abandonnée automatiquement, le message est dans le Moniteur CAT ;
* CLAR du FT-2000 : écriture par `RC;` puis `RU`/`RD`.

## Ajouter un autre poste
Dans `src\Radios.cs` : une fonction qui crée les éléments avec leurs commandes (voir `Ftdx10()`), un simulateur dans `src\Sim.cs` d'après le manuel, puis `--selftest`. Chaque élément est défini une seule fois (position par défaut, gabarit d'envoi, lecture, format de réponse).

## Compiler
`powershell -ExecutionPolicy Bypass -File build.ps1` (compilateur C# fourni avec Windows, rien à installer) → `dist\HamRadioLink.exe`.
Options : `--virtual`, `--radio=ft2000|ftdx5000|ftdx10|ft450|ft710|ft891|ft950|ft991a|ftdx101|ftdx3000|ts480|ts890`, `--data=dossier`, `--shot=image.png,ms,actions` (captures), `--selftest=rapport.txt`, `--dump=fichier.txt`.

## Autres Yaesu et Kenwood (FT-450D, FT-710, FT-891, FT-950, FT-991A, FTdx101D/MP, FTdx3000 ; TS-480, TS-890)
* **Même face avant que le FTdx10** pour les Yaesu : chaque élément dont la commande n'existe pas dans le **catalogue officiel du manuel CAT** du poste est retiré (liste dans le rapport de `--selftest`, lignes « NOTE »), le nombre de chiffres de la fréquence et les noms de modes sont adaptés (FT-450D / FT-950 / FTdx3000 : 8 chiffres). SPLIT passe par `FT` quand le poste n'a pas `ST`.
* **Kenwood** : face avant dédiée (TS-480 : S-mètre, SWR/COMP/ALC, RIT/XIT, NB, NR, beat canceller…; TS-890 : AGC `GC`, NB1, NOTCH, mode `OM0`/`OM1`, état émission annoncé par le poste avec `AI2;`).
* **Simulateur « piloté par catalogue »** (`src\CatSim.cs`) : il lit le catalogue du manuel (`catalogues\*.new.cat`, embarqué dans `src\Catalogs.cs`) et refuse toute commande inconnue ou dont le **nombre de caractères** ne correspond pas au format du manuel. **Les bornes (min/max) ne sont pas contrôlées** pour ces postes (le catalogue ne les contient pas). Réponses particulières Kenwood simulées (IF, SM, RM, BY, RA, PA).
* Source des catalogues : manuels CAT officiels, extraits dans `catalogues` (Yaesu, Kenwood) et `doc	v` (Icom CI-V). Deux erreurs de l extraction ont été corrigées (FB sur FT-950 et FTdx3000 : 8 chiffres).
* **À vérifier sur le vrai poste** : numéros des mesures `RM` des anciens modèles (le manuel n'est pas complet dans le catalogue), noms de modes des FT-450D/FT-950/FTdx3000 (basés sur la table commune), `ID` du TS-890S (024, non lisible dans l'extraction du manuel), plage de `PC` du TS-480HX (5 à 200 W), tables SH/SL du TS-480, baud par défaut (modifiable).

## Bouton « Ajouter » (vue config)
* Bouton **Ajouter** à côté de « vue config » : fenêtre où l'on choisit le **type** (bouton, touche allumé/éteint, potentiomètre, choix en rangée, vu-mètre, voyant), le **nom**, puis la **commande CAT** dans une liste de **toutes les commandes connues** (éléments de tous les postes, déjà prêts, puis catalogues des manuels Yaesu / Kenwood ; filtre de recherche). Pour une commande du catalogue le programme fabrique un modèle (dernier groupe de paramètres = valeur) à vérifier. L'élément est posé en haut à gauche, la fenêtre de clic droit s'ouvre pour l'ajuster, puis on le déplace.
* Comme les déplacements : **Valider** l'enregistre (`data\<poste>.custom.ini`), **Retour arrière** l'annule, **Réinit** supprime tous les éléments ajoutés. Clic droit sur un élément ajouté : bouton **Supprimer**.
* FTdx10 (et dérivés) : la touche **DNF** est maintenant sous **APF** dans le cadre DSP / FILTRES.

## Icom, Xiegu, Kenwood, Elecraft et autres Yaesu
- **Icom (CI-V)** : les 55 Icom de la liste de SDRLink (IC-7000 … IC-7851, IC-705/905/9700, IC-706, IC-746, IC-756, IC-775, séries 7xx et anciens à 1200 bauds) et 5 Xiegu (G90, X108G, X5105, X6100, X6200). La liaison binaire `FE FE <poste> E0 … FD` est assurée par le programme (menu Liaison, case **Adresse CI-V** si l'adresse du poste a été changée). Les fréquences vont en BCD sans que vous ayez à y penser.
- Chaque face avant est composée d'après la famille du modèle (récepteur double, tuner, DATA, RIT/XIT, manip CW...). Pour les 8 modèles dont le manuel CI-V est analysé (IC-7000, 7100, 7300, 7300MK2, 7410, 7610, 7760, 9700), chaque touche est vérifiée contre le catalogue du manuel et les touches inexistantes sont retirées (voir le rapport d'essai). Pour les autres, la face avant suit la famille et les commandes sont contrôlées contre l'ensemble des 8 manuels : **à vérifier sur le poste**, tout se corrige par clic droit en vue config.
- **Kenwood** : TS-590S/SG, TS-990S, TS-2000, TS-B2000, TS-870S, TS-570, TS-850S, TS-50S, TS-60S, TS-450S, TS-690S, TS-790, TS-930S, TS-940S, TS-950S/SDX, TS-440S, TS-140S, TS-680S, TS-711, TS-811 ; **Elecraft** K4, K3/K3S, KX3, KX2, K2. Seuls les manuels du TS-480 et du TS-890 sont analysés : ces postes reprennent leur face avant (réduite pour les anciens) et leurs commandes. Non vérifiés sur manuel.
- **Yaesu** en plus : FTdx1200, FTdx9000, FTX-1 (catalogues voisins).
- **Ajouter** : la liste ne propose plus que les commandes du poste choisi (ses éléments, puis le catalogue de son manuel).
- **Fermeture en vue config** : si des modifications ne sont pas enregistrées, le programme demande (Oui / Non / Annuler).
- **Correctif** : cliquer dans un grand cadre en vue config ne fait plus disparaître les boutons.
- **Nouvelle icône** (mini-récepteur) et **mises à jour dans `dist`** : l'ancien exe est renommé `HamRadioLink-<version>.exe`.

## Yaesu à protocole binaire (FT-817 / 818 / 857 / 897 en 5 octets ; anciens modèles à bloc d'état)
- Le moteur reste textuel ; `Y5Link` (src\YaesuBin.cs) traduit : `FAnnnnnnnnn;` (Hz, multiple de 10) → `P1..P4 = BCD en pas de 10 Hz`, CMD 01 ; `MDxx;` → CMD 07 ; `TX1/TX0` → 08 / 88 ; `LK` → 00 / 80 ; `SP` → 02 / 82 ; `CL` → 05 / 85 ; `VS;` → 81. Lectures : `FA;` `MD;` → CMD 03 (5 octets : fréquence + mode) ; `SM;` `BY;` → E7 (1 octet : S-mètre, squelch) ; `TX;` `PO;` `SW;` → F7 (1 octet : émission, puissance, SWR élevé). Les réponses sont rattachées à la commande en attente ; une réponse qui ne vient pas est abandonnée après 1,8 s.
- Vérifié : codage des trames, session complète contre un poste simulé sur fil binaire, mêmes contrôles que les autres postes.
- **Point faible** : aucun manuel CAT de ces postes n'était disponible ; le jeu de base vient de la connaissance du protocole. Le sens exact des bits des octets E7 / F7 (squelch, émission, SWR élevé) est à confirmer sur le poste. 2 bits de stop, 4800 / 9600 / 38400 bauds selon le menu CAT RATE.
- Les anciens FT-847, FT-650, FT-100, FT-600, FT-736R, FT-747 à FT-1000 utilisent des protocoles à bloc d'état repris de Hamlib, **sans manuel vérifié**.

## Icom IC-7760
Le poste **Icom IC-7760** a sa propre fenêtre (cascade, vumètres, commandes, export/import ⇅, options ⚙, monitoring CI-V). Les autres postes gardent la face avant habituelle. Réglages de cette vue : `data\ic7760.ini`.

## Vumètres, verrous, paramètres, export / import pour tous les postes
Vumètres barres/aiguille (clic droit), verrous (clic droit, cadre rouge), fenêtre **Paramètres ⚙** (couleurs, vumètres, molette, verrous, commande manuelle) et **Export/import ⇅** (réglages, dispositions, réglages du poste). Le poste virtuel est disponible pour tous les postes.

## Bouton TUNE (1.1)
En bas à droite de la face avant : un clic émet une tonalité de 1500 Hz sur la carte son du poste (choisie dans Paramètres ⚙ > Cartes son) avec le PTT par CAT ou le VOX du poste, 5 à 60 s ; second clic = arrêt. Niveau, durée, VOX et couleurs : Paramètres ⚙ > Bouton TUNE. Détail : `AIDE.md` (français), `HELP.md` (English).

