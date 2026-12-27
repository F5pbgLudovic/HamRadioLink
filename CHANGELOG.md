# Historique des versions

## 2.39 — 2026-12-27

- **2.39 (voix : HamRadioLink parle)** : nouvelle page **Paramètres (roue dentée) > « Voix »**, **désactivée au départ**, pour se servir du programme sans regarder l'écran. (1) Une fois activée, la voix dit la fréquence quand le cadran s'arrête, le changement de bande, le mode, le VFO et le split, la puissance, les réglages que l'on change, le passage en émission et en réception, les alertes (ROS, puissance, liaison perdue, émission coupée par le délai de sécurité, mauvais poste choisi) ; chaque annonce a sa case. (2) **Douze touches** lisent une valeur à la demande : F5 fréquence, F6 mode et filtre, F7 puissance, F8 ROS, F9 signal, F10 volume, F11 état complet, F12 silence, Maj+F5 liste des touches, Maj+F6 heure UTC, Maj+F7 écoute au casque, Maj+F11 répéter. Elles se changent dans **Raccourcis** ; une touche déjà attribuée n'est jamais remplacée. **Ctrl + Maj + V** met la voix en marche ou l'arrête. (3) La voix est une **voix française de Windows**, ou une voix enregistrée mot à mot (un fichier WAV par mot dans `data\voix\<nom>` ; une phrase dont un mot manque est dite par la voix de Windows). Aucune voix n'est fournie avec le programme ; voix, vitesse, volume et sortie se choisissent. Elle ne sort jamais par la carte son d'émission d'un poste ; au haut-parleur, elle se tait pendant l'émission et quand le VOX écoute le micro, sauf si « J'écoute au casque » est coché. (4) Elle ne fait que lire : rien n'est envoyé au poste. Coût mesuré : 0,05 % d'un cœur du processeur, 1,2 % pendant qu'elle parle. Essayée sur un vrai FT-2000 ; pour les autres postes, sur le poste virtuel seulement.

English: **2.39 (voice: HamRadioLink speaks)**: new page **Settings (gear) > "Voix"** (voice), **off by default**, to use the program without looking at the screen. (1) Once on, the voice says the frequency when the dial stops, band changes, mode, VFO and split, power, the settings you change, transmit and receive, and alerts (SWR, power, link lost, transmission cut by the safety timeout, wrong radio selected); each announcement has its own tick box. (2) **Twelve keys** read a value on demand: F5 frequency, F6 mode and filter, F7 power, F8 SWR, F9 signal, F10 volume, F11 full status, F12 silence, Shift+F5 list of keys, Shift+F6 UTC time, Shift+F7 headphone listening, Shift+F11 repeat. They can be changed in **Raccourcis** (shortcuts); a key already in use is never replaced. **Ctrl + Shift + V** switches the voice on or off. (3) It is a **French voice from Windows**, or a voice recorded word by word (one WAV file per word in `data\voix\<name>`; a sentence with a missing word is spoken by the Windows voice). No voice is shipped with the program, and announcements are in French; voice, speed, volume and output can be chosen. It never plays through a radio's transmit sound card; on a loudspeaker it stays silent while transmitting and while VOX listens to the microphone, unless "J'écoute au casque" (I use headphones) is ticked. (4) It only reads: nothing is sent to the radio. Measured cost: 0.05% of one processor core, 1.2% while speaking. Tried on a real FT-2000; for the other radios, on the virtual radio only.

- **2.39 (ordres parlés : HamRadioLink obéit à la voix)** : nouvelle page **Paramètres (roue dentée) > « Ordres parlés »**, **désactivée au départ**. (1) On tient une touche (**Ctrl de droite** au départ, modifiable ; celle de gauche ne fait rien), on parle après le bip, on lâche : HamRadioLink règle le poste, **le relit et dit ce que le poste a vraiment pris**. (2) On peut demander une valeur (« Puissance ? », « Signal ? », « État complet »), donner une fréquence (« 14 230 », « monte de 5 kilohertz »), une bande, un mode ou un VFO, et régler ce que possède le poste (« puissance 50 watts », « baisse le volume », « réducteur de bruit arrêt », « A G C lent »). « Annule » revient en arrière, « Aide » rappelle quoi dire ; la page donne la liste des phrases du poste affiché et un essai qui n'envoie rien. (3) **Sécurité** : une hausse de puissance, une forte hausse du volume, un changement d'antenne et un ordre mal entendu attendent un « oui ». Émission, accord d'antenne, VOX et ampli ne se commandent pas à la voix. Le micro ne s'ouvre pas pendant une émission, et les verrous de la face sont respectés. (4) La reconnaissance est celle de **Windows 10 et 11, en français**, sur le PC : le son n'est ni enregistré ni envoyé sur Internet, et le micro n'est ouvert que pendant que la touche est tenue. (5) L'écoute se fait dans un programme séparé, en priorité basse, pour ne jamais ralentir la commande du poste : le Gestionnaire des tâches montre donc un second « HamRadioLink.exe » (aucun travail au repos, 40 Mo de mémoire). Réponse le plus souvent en moins d'une seconde après la touche lâchée. Essayés avec un vrai micro sur un vrai FT-2000 (lire et régler la fréquence et la puissance) ; pour les 128 familles de postes, exécution vérifiée sur le poste virtuel seulement.

English: **2.39 (spoken commands: HamRadioLink obeys your voice)**: new page **Settings (gear) > "Ordres parlés"** (spoken commands), **off by default**. (1) Hold a key (**right Ctrl** at first, can be changed; the left one does nothing), speak after the beep, release: HamRadioLink sets the radio, **reads it back and says what the radio really took**. (2) You can ask for a value, give a frequency, a band, a mode or a VFO, and set whatever the radio has (power, volume, noise reduction, AGC…). "Annule" (undo) goes back, "Aide" (help) reminds you what to say; the page lists the phrases for the radio on screen and has a trial that sends nothing. (3) **Safety**: a power increase, a large volume increase, an antenna change and a command that was not heard clearly all wait for a "oui" (yes). Transmitting, antenna tuning, VOX and the amplifier cannot be voice-controlled. The microphone does not open during a transmission, and the locks set on the face are respected. (4) Recognition is the one built into **Windows 10 and 11, in French only**, on the PC: the sound is neither recorded nor sent over the Internet, and the microphone is open only while the key is held. (5) Listening runs in a separate low-priority program so that it never slows down radio control: Task Manager therefore shows a second "HamRadioLink.exe" (no work when idle, 40 MB of memory). The answer usually comes less than a second after the key is released. Tried with a real microphone on a real FT-2000 (reading and setting frequency and power); for the 128 radio families, commands checked on the virtual radio only.

- **2.39 (filtre de tête des FTdx3000, FTdx5000 et FTdx9000)** : après le choix de 600 Hz ou 300 Hz, la face montrait « AUTO » ; elle montre maintenant le bon filtre, et le clic suivant passe bien au filtre d'après. Essayé sur poste virtuel seulement.

English: **2.39 (roofing filter of the FTdx3000, FTdx5000 and FTdx9000)**: after choosing 600 Hz or 300 Hz the face showed "AUTO"; it now shows the right filter, and the next click moves on to the next one. Tested on the virtual radio only.

- **2.39 (Xiegu G90 : VFO B en service)** : quand le VFO B était sélectionné sur le poste, HamRadioLink réglait et surveillait l'autre VFO (flèches du clavier, raccourcis de fréquence, clic sur un spot, clavier du téléphone, voyant hors bande). Tout suit maintenant le VFO en service ; la case VFO A montre et règle toujours le VFO A, la case VFO B le VFO B. **Pour tous les postes**, quand le VFO B est en service, le voyant hors bande, le suivi de bande de l'ampli ACOM et la mesure ROS suivent le VFO B ; sur les faces Portable, les flèches et les raccourcis de fréquence aussi. Essayé sur poste virtuel seulement.

English: **2.39 (Xiegu G90: VFO B in use)**: when VFO B was selected on the radio, HamRadioLink set and watched the other VFO (keyboard arrows, frequency shortcuts, click on a spot, phone keypad, out-of-band light). Everything now follows the VFO in use; the VFO A box always shows and sets VFO A, and the VFO B box VFO B. **For every radio**, when VFO B is in use, the out-of-band light, the ACOM amplifier band tracking and the SWR measurement follow VFO B; on the Portable faces the arrows and frequency shortcuts do too. Tested on the virtual radio only.

- **2.39 (afficheur de fréquence des faces Portable)** : les chiffres touchaient l'indication du mode (« USB », « DATA-U »…) ; ils sont maintenant un peu plus bas, sur toutes les faces Portable. Même correction pour le petit afficheur du second VFO des IC-7300, IC-7610, IC-7850, IC-7851, IC-9700, X6100 et X6200.

English: **2.39 (frequency display of the Portable faces)**: the digits touched the mode indication ("USB", "DATA-U"…); they now sit slightly lower, on every Portable face. Same fix for the small second-VFO display of the IC-7300, IC-7610, IC-7850, IC-7851, IC-9700, X6100 and X6200.

- **2.39 (textes coupés ou cachés)** : (1) le **message d'état** en haut de la fenêtre était coupé après sa première ligne ; il prend maintenant jusqu'à quatre lignes quand la place est libre, et deux lignes sinon. (2) Pages des **Paramètres** : le bouton « Fermer » de Couleurs de l'interface n'est plus à moitié caché, trois textes coupés se lisent en entier (Touche FT8/FT4, Réglage S-mètre puissance et Pmax, Programmes au démarrage), le curseur d'Alerte ROS n'est plus rogné, et la barre de défilement inutile de la page IC7760 a disparu. Les 28 pages ont été contrôlées sur 111 modèles de postes.

English: **2.39 (truncated or hidden texts)**: (1) the **status message** at the top of the window was cut after its first line; it now takes up to four lines when there is room, and two lines otherwise. (2) **Settings** pages: the "Fermer" (close) button of Couleurs de l'interface is no longer half hidden, three truncated texts can be read in full (Touche FT8/FT4, Réglage S-mètre puissance et Pmax, Programmes au démarrage), the Alerte ROS slider is no longer clipped, and the useless scroll bar of the IC7760 page is gone. All 28 pages were checked on 111 radio models.

- **2.39 (partage par port COM virtuel sous Windows 11)** : l'essai d'autorisation automatique de com0com est retiré, car Windows le refusait chez un utilisateur (« Windows n'a pas retiré la règle, code 1 »). Une fenêtre dit maintenant pourquoi Windows bloque ce pilote (code d'erreur 52) et donne deux solutions : le serveur TCP, sans rien changer à Windows, ou la marche à suivre de Microsoft. Un pilote déjà refusé est reconnu avant de créer une nouvelle paire, et la version de Windows est notée dans le journal des commandes. Essayé avec un refus simulé seulement.

English: **2.39 (virtual COM port sharing on Windows 11)**: the automatic com0com authorisation is removed, because Windows refused it for a user ("Windows n'a pas retiré la règle, code 1"). A window now says why Windows blocks this driver (error code 52) and gives two solutions: the TCP server, with nothing to change in Windows, or Microsoft's own procedure. A driver already refused is recognised before creating another pair, and the Windows version is written to the command log. Tested with a simulated refusal only.

## 2.38 — 2026-12-26

- **2.38 (journal : indicatifs proposés pendant la frappe, commentaire repris)** : (1) fenêtre **Ajouter** : dès **3 caractères** (par exemple F5P), l'onglet Logbook affiche les indicatifs du journal qui commencent ainsi, une ligne par indicatif avec son dernier contact, le plus récent en haut (100 au maximum) ; la liste se resserre à chaque lettre ; un clic reprend l'indicatif, ses anciens contacts et ses infos. Affichage en 0,06 s environ sur un journal d'essai de 260 000 contacts ; si la base est trop lente (deux recherches de suite au-delà de 0,1 s), les propositions s'arrêtent jusqu'au prochain lancement. (2) Un **contact reçu en direct** (FT8…) sans commentaire reprend le **dernier commentaire écrit** pour cet indicatif, en remontant dans le temps tant qu'il est vide ; un commentaire déjà présent est gardé, l'import d'un fichier ADIF ne change rien. Ce commentaire part aussi vers les logs en ligne, sauf si « Ne pas transmettre les commentaires » est coché. (3) Fenêtre Ajouter plus rapide : la liste se redessine sans clignoter.

English: **2.38 (logbook: callsigns suggested while typing, comment carried over)**: (1) **Add** window: from **3 characters** (e.g. F5P), the Logbook tab shows the callsigns of the log that start that way, one line per callsign with its last contact, most recent first (100 at most); the list narrows with each letter; a click takes the callsign, its previous contacts and its details. Shown in about 0.06 s on a test log of 260,000 contacts; if the database is too slow (two searches in a row over 0.1 s), suggestions stop until the next start. (2) A **contact received live** (FT8…) without a comment takes the **last comment written** for that callsign, going back in time while it is empty; a comment already present is kept, and importing an ADIF file changes nothing. This comment is also sent to the online logs, unless "Ne pas transmettre les commentaires" (do not send comments) is ticked. (3) Faster Add window: the list redraws without flicker.

## 2.37 — 2026-12-25

- **2.37 (serveur de commandes : plus de « TX = 1 » fantôme)** : (1) quand le poste choisi pour le serveur de commandes IP, le serveur DDE ou le serveur TCI n'a plus de liaison alors que son **jumeau** (face classique <-> face Portable, tous les postes qui ont les deux) est connecté, c'est le jumeau qui répond : changer de face ne laisse plus le logiciel client lire les dernières valeurs d'un poste déconnecté (fréquence, mode, émission). (2) Un poste déconnecté répond toujours « TX = 0 » (avant, la dernière valeur lue restait servie, par exemple 1 si la liaison avait été quittée en pleine émission) ; l'état émission est aussi effacé à la déconnexion. Essai automatique ajouté (poste déconnecté en pleine émission).

English: **2.37 (command server: no more phantom "TX = 1")**: (1) when the radio chosen for the IP command server, the DDE server or the TCI server has no link while its **twin** (classic face <-> Portable face, every radio that has both) is connected, the twin answers: switching faces no longer lets the client software read the last values of a disconnected radio (frequency, mode, transmit). (2) A disconnected radio always answers "TX = 0" (before, the last value read stayed served, e.g. 1 if the link was left in mid-transmission); the transmit state is also cleared on disconnect. Automatic test added (radio disconnected while transmitting).

## 2.36 — 2026-12-24

- **2.36 (Paramètres auto USB/LSB, face FT-2000, fermeture avec progression et bouton Annuler)** : (1) **Paramètres (roue dentée) > « Paramètres auto USB/LSB »**, classé à sa place alphabétique. Chaque fonction est suivie d'une case : **COMP / MIC EQ** (compresseur et égaliseur du micro ensemble ; FT-2000 : PR1 ; FTdx5000 : PROC seul car PROC et MIC EQ partagent la commande PR), **DNR**, **CONT**, **DNF** et **Bande passante d'émission** (liste : 400-2600, 300-2700, 200-2800, 100-2900, 50-3000 ; le FTdx10 appelle la plus large 50-3050). Les fonctions cochées sont activées **une seule fois**, dès que le poste passe en USB ou en LSB, change de bande (y compris par une fréquence tapée dans le programme) ou quand on **reclique sur USB ou LSB**, même si le poste y est déjà. Ce n'est **pas** une surveillance permanente : aucun minuteur, la vérification se fait à l'instant de l'événement (un envoi groupé, relu puis renvoyé si le poste ne l'a pas pris, comme la touche FT8/FT4). Rien en CW ni en mode numérique, rien quand la touche FT8/FT4 est enclenchée. Les cases sont propres à chaque poste, et seules les fonctions que possède le poste connecté sont listées (le TX BPF n'est réécrit que s'il diffère de celui du poste). Moteur : RigAuto.cs. (2) **Face FT-2000 classique** : NOTCH et CONTOUR sont échangés (potentiomètre et bouton), et DNR est placé sous WIDTH, de la même forme que DNF qui est à sa gauche. (3) **Fermeture du programme pendant le transfert du log en ligne** : l'encart « Transfert du log en cours » montre maintenant le service et la progression (contacts envoyés / total, barre) et un bouton **Annuler** : le transfert s'arrête proprement après le lot en cours (pause entre lots coupée), les contacts déjà partis restent marqués envoyés et le reste repartira plus tard (prochain démarrage ou prochain envoi). Sans annulation, au bout de 90 s l'arrêt est demandé tout seul (30 s au plus d'attente). Un transfert déjà en cours au moment de quitter est aussi attendu. Essayé : poste virtuel FT-2000 (18 vérifications : USB, nouveau clic, changement de bande, même bande, CW, LSB, cases décochées), encart de fermeture avec un faux envoi (progression, Annuler, arrêt avant la fin), autotests ptt et srv inchangés ; PAS essayé sur un vrai poste ni avec un vrai service en ligne. Essais intégrés : `HRL_ONLY=autossb` et `HRL_ONLY=autosend`.

English: **2.36 (auto USB/LSB settings, FT-2000 face, quit with progress and Cancel button)**: (1) **Settings (gear) > "Paramètres auto USB/LSB"**, listed in alphabetical order. Each function is followed by a tick box: **COMP / MIC EQ** (compressor and mic equaliser together; FT-2000: PR1; FTdx5000: PROC only because PROC and MIC EQ share the PR command), **DNR**, **CONT**, **DNF** and **Transmit bandwidth** (list: 400-2600, 300-2700, 200-2800, 100-2900, 50-3000; the FTdx10 calls the widest one 50-3050). Ticked functions are switched on **once**, as soon as the radio goes to USB or LSB, changes band (also by a frequency typed in the program) or when you **click USB or LSB again**, even if the radio is already there. It is **not** a permanent watcher: no timer, the check is done at the moment of the event (one grouped send, read back and re-sent if the radio did not take it, like the FT8/FT4 key). Nothing in CW or digital modes, nothing while the FT8/FT4 key is on. The boxes are per radio, and only the functions the connected radio has are listed (the TX BPF is rewritten only if it differs from the radio's). Engine: RigAuto.cs. (2) **Classic FT-2000 face**: NOTCH and CONTOUR are swapped (knob and key), and DNR sits under WIDTH, the same shape as DNF on its left. (3) **Quitting during the online log transfer**: the "Transfert du log en cours" box now shows the service and the progress (contacts sent / total, bar) and a **Cancel** button: the transfer stops cleanly after the current batch (pause between batches cut short), contacts already sent stay marked as sent and the rest will go later (next start or next upload). Without cancelling, after 90 s the stop is requested automatically (30 s wait at most). A transfer already running when you quit is waited for too. Tried: virtual FT-2000 (18 checks: USB, click again, band change, same band, CW, LSB, boxes unticked), quit box with a fake upload (progress, Cancel, stop before the end), ptt and srv self-tests unchanged; NOT tried on a real radio or with a real online service. Built-in tests: `HRL_ONLY=autossb` and `HRL_ONLY=autosend`.

## 2.35 — 2026-12-24

- **2.35 (économie de ressources)** : audit de consommation puis corrections. (1) Les touches et rangées de touches ne sont plus redessinées 11 fois par seconde sans raison : elles ne le sont que si ce qu'elles affichent change (rafraîchissement de sécurité toutes les 1,5 s). (2) Minuteur principal de 30 à 50 ms ; minuteur de la fenêtre IC-7760 de 10 à 20 ms. (3) **Fenêtre réduite** : plus aucune synchronisation ni peinture des éléments (sauf si un téléphone regarde l'image) ; les gardes, le délai de sécurité du PTT et les alarmes continuent. (4) Les trois gardes (ROS, puissance, ampli) partagent un seul minuteur de 100 ms ; le serveur du téléphone ne fabrique plus d'image ni de texte d'état tant qu'aucun téléphone n'est connecté ; les fenêtres de menus du poste ne relisent plus le poste quand elles sont réduites. (5) Boucle d'envoi du son TCI : pause de 5 à 10 ms. (6) Moins de réallocations de dessin grâce à (1). (7) **Réglages (settings.ini)** : les écritures sont regroupées (une seule, 0,4 s après la dernière modification) et forcées à la fermeture, avant la sauvegarde des données et avant le Log de dépannage. Mesure en poste virtuel, au repos : 4,5 % du processeur avant, 0,7 % après ; fenêtre réduite : 0 %. Contrôlé par un essai automatique de repeinture (aucune touche figée, option de test --shot=…,stale) et par un faux client de téléphone. Non mesuré sur un vrai poste ni avec un vrai téléphone.

English: **2.35 (resource savings)**: consumption audit, then fixes. (1) Buttons and button rows are no longer repainted 11 times a second for nothing: only when what they show changes (safety refresh every 1.5 s). (2) Main timer 30 to 50 ms; IC-7760 window timer 10 to 20 ms. (3) **Minimized window**: no more element sync or painting (unless a phone is watching the image); guards, the PTT safety timeout and alarms keep running. (4) The three guards (SWR, power, amplifier) share one 100 ms timer; the phone server builds no image or status text while no phone is connected; the rig menu windows no longer poll the rig when minimized. (5) TCI audio send loop: pause 5 to 10 ms. (6) Fewer paint allocations thanks to (1). (7) **Settings (settings.ini)**: writes are coalesced (a single one, 0.4 s after the last change) and forced on exit, before the data backup and before the troubleshooting log. Measured with the virtual rig, idle: 4.5 % CPU before, 0.7 % after; minimized: 0 %. Checked by an automatic repaint test (no stuck button, test option --shot=...,stale) and by a fake phone client. Not measured on a real rig or with a real phone.

## 2.34 — 2026-12-23

- **2.34 (raccourcis clavier réglés par l'opérateur)** : Paramètres (roue dentée) > **Raccourcis**, classé à sa place alphabétique. À droite, la liste des commandes, avec en face une case vide qui se remplit toute seule : on clique dans la case et on tape la combinaison voulue (Ctrl + F5, F9, Alt + T…) ; Retour arrière, Suppr ou le bouton **Effacer** vident la case. **Aucune combinaison n'est fournie d'office.** Commandes : **Émission** (PTT en bascule, PTT maintenu = émet tant que la touche est enfoncée et coupe au relâchement ou si la fenêtre perd le focus, couper l'émission), **Fréquence** (± un pas, ± 1 kHz), **Programme** (Connecter/Déconnecter, Lock, Log, Serveur, Partage, Ampli, Moniteur CAT, Alertes, Paramètres) et **touches du poste affiché** (chaque bascule et chaque action ; pour chaque menu à choix : valeur suivante et valeur précédente), réglées par poste. Les touches du poste passent par un vrai clic sur l'élément : verrous et confirmations respectés. Refus d'une combinaison déjà utilisée (avec le nom de la commande) et des touches seules réservées (flèches, Échap, Tab, Entrée, Espace). Les raccourcis agissent quand HamRadioLink est la fenêtre active (pas de raccourci global Windows) ; ils sont sans effet quand le focus est dans une zone de texte, en vue config ou programme verrouillé ; la répétition automatique d'une touche ne relance pas une commande (sauf la fréquence). Enregistrés dans settings.ini (`sc.<commande>`, `sc.<poste>.<commande>`). Code : `src/Shortcuts.cs`, page `ShortPage` de `Options.cs`, `RunShortcut` de `MainForm.cs`. Potentiomètres non inclus. **Non essayé avec de vraies touches ni avec un vrai poste.** Retour d'un testeur : ampli **ACOM 700S** (micrologiciel 2.3) confirmé en lecture et en arrêt ; la mise en marche n'est pas essayée (elle exige un câble RS232 complet : lignes DTR et RTS).

English: **2.34 (keyboard shortcuts set by the operator)**: Settings (gear) > **Raccourcis**, listed in alphabetical order. On the right, the list of commands, each with an empty box that fills itself in: click in the box and press the wanted combination (Ctrl + F5, F9, Alt + T…); Backspace, Delete or the **Effacer** button clears it. **No combination is supplied by default.** Commands: **Transmit** (PTT toggle, PTT held = transmits while the key is down and stops on release or when the window loses focus, stop transmitting), **Frequency** (± one step, ± 1 kHz), **Program** (Connect/Disconnect, Lock, Log, Server, Share, Amplifier, CAT monitor, Alerts, Settings) and **keys of the displayed radio** (every toggle and every action; for each choice menu: next value and previous value), set per radio. Radio keys go through a real click on the element, so locks and confirmations are respected. A combination already in use is refused (naming the command), and so are reserved lone keys (arrows, Esc, Tab, Enter, Space). Shortcuts work when HamRadioLink is the active window (no global Windows hotkey); they do nothing while a text box has the focus, in config view or when the program is locked; key auto-repeat does not re-run a command (except frequency). Stored in settings.ini (`sc.<command>`, `sc.<radio>.<command>`). Code: `src/Shortcuts.cs`, `ShortPage` in `Options.cs`, `RunShortcut` in `MainForm.cs`. Knobs not included. **Not tried with real key presses nor on a real radio.** Tester feedback: **ACOM 700S** amplifier (firmware 2.3) confirmed for readout and switch-off; switch-on not tried (it needs a full RS232 cable: DTR and RTS lines).

## 2.33 — 2026-12-23

- **2.33 (journal : nouvelle fenêtre Add après validation, envoi automatique à l'arrêt du programme)** : (1) **Journal > Edit > « Rouvrir Add après validation »** (coché par défaut) : après avoir validé une fenêtre Add, le contact est ajouté et une nouvelle fenêtre Add s'ouvre (fréquence et mode du poste repris) ; Annuler ou Échap n'ouvre rien ; décocher la case pour l'ancien comportement (clé `add.again`). (2) **Envoi automatique** : à l'arrêt du programme, les contacts en attente partent tout de suite même avec « Envoi après 30 minutes / 1 heure / 2 heures », avec un encart « Transfert du log en cours… HamRadioLink s'arrêtera dès qu'il sera terminé. » (90 s au plus ; le reste repart au prochain démarrage) ; fermer seulement la fenêtre du journal ne change rien. (3) **Essais** (aucun changement du programme) : test du FT-2000 aligné sur la position actuelle de CLAR, faces Portable FT-2000/FTdx10 exclues des essais d'échelles et de boutons, bouton MENU des faces Portable reconnu par la clé de base. Non essayé sur une vraie base ni de vrais services en ligne.

English: **2.33 (logbook: new Add window after saving, automatic upload when the program quits)**: (1) **Logbook > Edit > "Add again after saving"** (ticked by default): after saving an Add window the contact is added and a new Add window opens (radio frequency and mode filled in); Cancel or Esc opens nothing; untick the box for the old behaviour (key `add.again`). (2) **Automatic upload**: when the program quits, pending contacts are sent at once even with "Send after 30 minutes / 1 hour / 2 hours", with a box "Log transfer in progress… HamRadioLink will quit as soon as it is finished." (90 s at most; the rest resumes at the next start); closing only the logbook window changes nothing. (3) **Tests** (no program change): FT-2000 test aligned on the current CLAR position, FT-2000/FTdx10 Portable faces excluded from the scale and knob tests, MENU key of Portable faces recognised through the base key. Not tried on a real database or real online services.

## 2.32 — 2026-12-22

- **2.32 (harmonie et symétrie de toutes les faces)** : (1) **Espaces égaux** : dans les rangées et colonnes de 3 touches ou plus, les écarts entre touches sont rendus identiques (une grille entière est corrigée d'un bloc pour que les colonnes restent alignées). (2) **Tailles identiques** : les touches de même nature d'une rangée ou d'une colonne qui ne différaient que de 8 points au plus prennent la même taille (centre conservé). (3) **Alignement** : 0 écart de 1 à 4 points restant sur les 254 faces ; chaque retouche est annulée si elle crée un nouvel écart ou un chevauchement. (4) **FT-991A (face DF5DP)** : les touches doublons ZIN, FAST, etc. qui chevauchaient la disposition DF5DP sont masquées (leurs équivalents existent à gauche du pavé DTMF). (5) Essais : modes `alignaudit`, `ovlaudit`, `gapaudit` et capture de toutes les faces (`--shot=…,60000,allfaces`). HRL_NOSNAP=1 désactive tout, HRL_NOGAPS=1 seulement les espaces. Restent environ 200 rangées à espaces différant d'un point (écart total impossible à répartir en nombres entiers). Les positions réglées par l'utilisateur ne bougent pas.

English: **2.32 (harmony and symmetry of every face)**: (1) **Equal gaps**: in rows and columns of 3 or more keys, the gaps between keys are made identical (a whole grid is corrected as one block so columns stay aligned). (2) **Identical sizes**: keys of the same kind in a row or column that differed by 8 points or less now share the same size (centre kept). (3) **Alignment**: no remaining 1 to 4 point misalignment on the 254 faces; every adjustment is undone if it creates a new misalignment or an overlap. (4) **FT-991A (DF5DP face)**: duplicate keys ZIN, FAST, etc. that overlapped the DF5DP layout are hidden (their equivalents sit left of the DTMF pad). (5) Tests: modes `alignaudit`, `ovlaudit`, `gapaudit` and capture of all faces (`--shot=…,60000,allfaces`). HRL_NOSNAP=1 disables everything, HRL_NOGAPS=1 only the gaps. About 200 rows remain whose gaps differ by one point (the total cannot be split into whole numbers). Positions set by the user are left alone.

## 2.31 — 2026-12-22

- **2.31 (retours d'un testeur : bouton AF de l'IC-7760, connexion automatique de l'ampli, alignement au pixel de toutes les faces, Log de dépannage, menu des Paramètres trié)** : (1) **IC-7760 par le LAN** : la case « Le bouton AF règle le volume du son LAN sur le PC » est enfin prise en compte par la face propre de l'IC-7760 (le bouton ne touche plus le poste). (2) **Ampli IC-PW2** : si la connexion automatique au démarrage échoue (réseau pas prêt), nouvel essai toutes les 8 s, 6 fois au plus. (3) **Alignement** : sur toutes les faces, les touches et potentiomètres voisins (1 à 4 points d'écart) reprennent le même haut, bas, bord gauche, bord droit et la même taille ; les positions que vous avez réglées vous-même ne bougent pas. (4) **Paramètres > Log de dépannage** : rapport (version, ordinateur, ports, cartes son, réglages sans mots de passe, état de l'ampli et du son LAN, événements des dernières 24 h) avec bouton Exporter… à droite. (5) Menu des Paramètres en ordre alphabétique, « Mise à jour » à part tout en bas. Non essayé sur un vrai IC-PW2 ni un vrai IC-7760 ; micro d'émission LAN de l'IC-7760 toujours muet chez le testeur (cause non trouvée).

English: **2.31 (tester feedback: IC-7760 AF button, amplifier auto-connect, pixel alignment of all faces, Troubleshooting log, sorted Settings menu)**: (1) **IC-7760 over LAN**: the box "The AF button sets the LAN sound volume on the PC" is now honoured by the IC-7760's own face (the button no longer touches the radio). (2) **IC-PW2 amplifier**: if the automatic connection at startup fails (network not ready), it retries every 8 s, up to 6 times. (3) **Alignment**: on every face, neighbouring keys and knobs (1 to 4 points apart) share the same top, bottom, left edge, right edge and size; positions you set yourself are left alone. (4) **Settings > Troubleshooting log**: report (version, computer, ports, sound cards, settings without passwords, amplifier and LAN sound state, events of the last 24 h) with an Export… button on the right. (5) Settings menu in alphabetical order, "Update" set apart at the bottom. Not tried on a real IC-PW2 or IC-7760; the IC-7760 LAN transmit microphone is still silent for the tester (cause not found).

## 2.30 — 2026-12-21

- **2.30 (retours d'un testeur sur l'ampli IC-PW2 et le son LAN de l'IC-7760, mode démo, retour de la puissance après TUNE)** : (1) **IC-PW2** : une touche refusée ou sans effet (antenne ou entrée inactive) affiche un message et la liaison reste active (avant : coupure) ; les cadres orange/vert des touches enclenchées s'affichent tout de suite (tous les boutons concernés) ; ON vert quand l'ampli est allumé, OFF rouge quand il est éteint ; si l'afficheur de l'ampli est en vue aiguille, le réseau ne transmet pas les mesures et le panneau le dit. (2) **Mode démo de l'ampli** : case « Mode démo » dans la gestion de l'ampli (ampli simulé, ni ampli ni réseau), boutons Émission démo / Cycle auto / Protection sur le panneau. (3) **IC-7760 par le LAN** (Paramètres > Réglages complémentaires IC7760, bloc « Son par le LAN Icom ») : listes « Sortie du son reçu » (carte ou câble audio virtuel) et « Micro envoyé au poste », case « Octets du son inversés » (à cocher si l'on n'entend qu'un souffle), case « Le bouton AF règle le volume du son LAN sur le PC » (aussi au clic droit sur le volume), ligne d'état « Liaison actuelle… » avec paquets et niveau reçus ; pris en compte à la connexion suivante. (4) **TUNE, puissance remise** : la puissance d'origine est mémorisée jusqu'à ce que le poste confirme le retour (relue, renvoyée 4 fois au plus), reprise au TUNE suivant si elle n'était pas revenue, alerte sinon ; l'annulation pendant le délai de 0,7 s et le bouton Test passent par la même routine. Non essayé sur un vrai IC-PW2, un vrai IC-7760 ni en émission réelle.

## 2.29 — 2026-12-21

- **2.29 (ampli Icom IC-PW2 par le réseau, page des réglages élargie)** : (1) **Ampli IC-PW2** : Ampli > clic droit > « Icom IC-PW2 (par le réseau) » ; adresse, port TCP (50200), identifiant et mot de passe de l'ampli (mot de passe rangé chiffré pour la session Windows) ; un ampli par poste, donc possible sur tous les postes. Panneau : ON/OFF, OPERATE/STANDBY, TUNER, TUNE (appui long), niveau 500 W / 1 kW (1 kW seulement si l'alimentation 180–264 V est déclarée), entrée 1/2, antennes 1 à 6, voyants RX/TX/PROTECTION et six vumètres en barres (Po, ALC, ROS, Id, Vd, température du PA **relative COOL→HOT, pas en degrés**) ; air entrant en °C et humidité. Les valeurs en W, A, V et ROS sont des estimations d'après l'échelle de l'afficheur. Sécurité : aucune commande en émission (sauf repasser en veille), sans état récent, avec protection active ou entrée inconnue ; une commande jamais rejouée, liaison coupée si le résultat n'est pas constaté. Adresse « SIMULATEUR » = ampli simulé. Liaison reconstituée d'après des observations publiques, **non essayée sur un vrai IC-PW2** ; fermer avant le logiciel RS-PW2 d'Icom. (2) **Paramètres** : menu de gauche plus large et textes de « Son par le LAN Icom » entièrement visibles. (3) **Essais** : les 24 échecs des tests de protocole sur les faces Portable (comparaison de la clé sans retirer « -portable ») sont corrigés, test `HRL_ONLY=pw2` ajouté.

## 2.28 — 2026-12-20

- **Retour d'essai IC-7760 d'un testeur** : mémoires, NB, ANT, vue config, délai d'émission, molette = OK en 2.27.
- **Assistant MariaDB** (src\journal\Embedded.cs `DownloadVerified`, SetupForm, UpdateEngine) : « Somme de contrôle incorrecte » = fichier reçu d'un miroir au hasard (URL officielle = redirection) ; maintenant 3 essais puis repli sur archive.mariadb.org, journal : taille, SHA-256 obtenu et attendu. Non essayé en réel (téléchargement de ~100 Mo non lancé).
- **IC-7760, touches ON / OFF** (src\ic7760\Rig.cs `PowerOn/PowerOff`, MainForm) : dans la rangée TUNER/TUNE ; OFF = 18 00 avec confirmation, ON = 18 01 précédé de 40 octets FE (sauf poste virtuel). Réveil par le LAN non confirmé sur vrai poste.
- **IC-7760, audio par la liaison LAN** (src\IcomLan.cs `DecodeAudio/EncodeAudio/SendAudio`, src\IcomLanAudio.cs, ic7760\LanLink.cs) : flux 50003, PCM 16 bits mono 48 kHz, paquets de 10 ms, octets gros-boutistes (clé `iclan.le` pour inverser) ; réception ramenée à 16 kHz vers RigMonitor.Feed, micro de « Micro vers le poste » envoyé seulement en émission (IsTx = rig.Ptt). Paramètres > Réglages complémentaires IC7760 : détection automatique (LAN = son par le réseau et écoute/micro USB suspendus via RxAudio.Update / MicRoute.Update ; USB = carte son du poste), cases réception / émission, niveau du micro (clés iclan.auto, iclan.audio, iclan.txaudio, iclan.txgain). Essais : HRL_ONLY=icom (288 vérifs OK). JAMAIS essayé sur un vrai poste.
- **Étalonnage IC-7760** : « Connectez d'abord le poste » venait de rig.Link==null ; remplacé par !rig.Live (Options.cs x4, RosSweep.cs). Les vumètres Po, SWR, ALC de la fenêtre IC-7760 appliquent les points d'étalonnage « ic7760 » (CalPo/CalSwr/CalAlc). COMP, Id, Vd non étalonnables (absents de la définition commune). Vumètre à aiguille : TX en haut à droite sous MAIN/SUB, puissance réglée toujours en bas à gauche (non vérifié à l'écran).
- **Harmonisation des touches, toutes les faces** (src\FaceSnap.cs `SnapSizes`, appelée en fin de Harmonize et de PortableFrom) : largeurs et hauteurs presque égales (tolérance 8 %, 2 à 6 points) ramenées à la valeur la plus fréquente, centre conservé, sans sortir du cadre ni chevaucher ; faces FT-2000, FTdx10, FT-991A DF5DP, FTdx5000-F9PK exclues ; HRL_NOSNAP=1 désactive. Mesure (HRL_ONLY=snap) : paires de touches de taille presque égale 1263 -> 297 sur 254 postes. Fenêtre propre de l'IC-7760 non concernée.
- **Essais** (src\SelfTest.cs) : les 5901 « échecs de disposition » des faces Portable existaient déjà en 2.27 et venaient du contrôle, pas des faces : il comptait les touches retirées, exigeait un cadre sur les faces Portable (sans cadre), appliquait la hauteur des faces paysage (980) aux faces Portable (jusqu à 1086) et refusait la touche de pas posée sur la molette (voulu). Corrigé ; nouveaux modes HRL_ONLY = icom, snap, ovl, dp.

## 2.27 — 2026-12-20

- **Journal, changer le report Sent de la sélection** (src\journal\LogbookForm.cs) : entrée « Changer le report Sent de la sélection… » dans le menu clic droit de la liste ; `ChangeSent()` : `Ui.Prompt` (599 par défaut, 1 à 10 caractères), UPDATE COL_RST_SENT par lots de 500, `LogUndo.Snap/Record` (annulable), `ReloadKeep`. Compilé, non essayé sur une vraie base. MainForm.cs : version 2.27.

## 2.26 — 2026-12-20

- **Envoi aux logs en ligne, barre pleine si rien à envoyer** (src\journal\Send.cs) : `StartWorker` n'ouvrait aucun fil pour un service à file vide, sa barre restait à 0 ; nouvelle `MarkEmpty` : texte « rien à envoyer… (0 / 0) », Maximum = Value = 1. Compilé, non essayé avec de vrais services. MainForm.cs : version 2.26.

## 2.25 — 2026-12-19

- **Serveur de commandes IC-7760** (src\ic7760\CmdBridge.cs, CmdServer.IcRig) : les commandes du protocole IP compatible HRD (texte ou binaire v5) sont traduites vers le moteur CI-V de l'IC ; écriture refusée si non connecté ; PTT serveur coupé après ptt.timeout.ic7760 (180 s par défaut).
- **Bouton Connecter** : OnTick commun réinitialisait le bouton depuis le moteur commun vide ; MainForm.IcShown le court-circuite. **Partage** : ApplyAppLock ne le désactive plus ; src\ic7760\IcShare.cs (IcShareLink) enveloppe la liaison, copie les trames vers COM/TCP, renvoie celles du logiciel partagé ; écriture sortante dans un fil dédié (file de 4000 trames) car une écriture COM sans lecteur bloquait 500 ms par trame toute la liaison ; ns.WriteTimeout 300 ms.
- **Miroir** (src\ic7760\IcMirror.cs) : Rig.Ic / Live / IcSync / IcSet ; AmpGuard, RosGuard, PmaxGuard utilisent Live ; l'IC reste connecté caché au changement de poste (UpdateIc) ; RemoteSrv.Hit gère la face IC. **ANT au démarrage** : clé antstart (ic7760.ini), SelectAnt(0/1), menu clic droit ANT.
- Essais (copie isolée --virtual) : serveur 68 contrôles, TCI 1837, ampli 51, PTT 6 OK ; partage TCP entrant (14074000 -> 7074000) et sortant ; COM sortant. Jamais essayé sur un vrai IC-7760, ni avec un vrai logiciel partagé, ni appuis tactiles réels. MainForm.cs : version 2.25.

## 2.24 — 2026-12-19

- **IC-7760, vue config dans le bandeau commun** (src\ic7760\LayoutEdit.cs, src\MainForm.cs) : la barre flottante ShowEditBar est supprimée ; MainForm.IcEd / IcButtons / IcView affichent Valider, Retour arrière, Retour avant, Réinit, Aligner, Aide dans le bandeau et les routent vers ic.EditValidate/EditUndo/EditRedo/EditReset/EditAlign/EditHelp ; l'événement EditChanged met à jour compteurs et bouton Valider ; même avertissement à l'entrée ; Settle() termine la vue config de l'IC-7760 avant un changement de poste.
- **Boutons qui disparaissaient** : un bouton déplacé hors de son cadre (Group) était coupé par ce cadre. Rehome / Container le font passer dans le cadre sous son centre (ou la scène), au glissement comme aux flèches ; la disposition mémorise chemin=x,y,w,h@parent (s = scène) ; Cap + Orig.P : Retour arrière, Retour avant et Réinit rendent aussi le parent ; BringToFront pour rester visible.
- Essai TestLayoutMove (action `lay7760m`) : déplacements souris simulés, enregistrement puis relecture identiques. Jamais essayé à la main sur le vrai poste. MainForm.cs : version 2.24.

## 2.23 — 2026-12-19

- **Envoi aux logs en ligne simultané** (src\journal\Send.cs) : `SendAllForm.Run` ne boucle plus sur les services ; un fil par service (`RunSvc`), file `SendSvc.Queue`/`Pending`/`Total`/`Since`/`LastEnd`, verrou par service `WireFor(clé)` à la place de `Wire` (AutoSend.cs aussi), `AutoWaiting` inchangé ; `Online.Refused` est `[ThreadStatic]` et recopié dans le fil d'envoi, passé à `BatchDone(SendSvc, List<Qso>, HashSet<int>)` et `LogbookForm.MarkSentTo(s, part, refused)`.
- **Ajout à l'envoi en cours** : `SendAllForm.Current`, `TryJoin(services, QSO)` / `Join` (appelés par `LogbookForm.SendAllGo` et `SendAllOnline` avant d'ouvrir une fenêtre) : `Enqueue` (hors déjà envoyés et déjà en attente), `StartWorker`, `AddRow` (nouvelle ligne et fenêtre agrandie), fin de service sous le verrou `life` (`EndSvc`, `Finish`) pour qu'un ajout immédiat ne soit pas écrasé ; pause du service respectée entre deux lots même après une reprise.
- **Serveur > Android / Web** (ServerDlg.cs) : case « TLS seulement » : avertissement à la coche (fenêtre Oui / Non, Non par défaut), message différent si `remote.tls` n'est pas coché (RemoteSrv ignore alors tlsOnly), case en rouge tant qu'elle est cochée.
- **Aide ACOM** (AIDE.md, README.md, CHANGELOG 1.49, commentaire d'AcomModels.cs) : le modèle choisi fait foi (`AcomModel.For`), le modèle annoncé n'est que relevé au journal.
- JournalTest : 3 vérifications ajoutées (départ simultané, ajout à un envoi en cours avec service fini + service nouveau, refus d'ajout après la fin). MainForm.cs : version 2.23.
- Essais en copie isolée (50 vérifications, 1 échec DX Cluster « trame lue » non comparé à la 2.22). Jamais essayé sur de vrais services en ligne ni avec un vrai clic sur l'avertissement.

## 2.22 — 2026-12-19

- **IC-7760 vue config** (nouveau src\ic7760\LayoutEdit.cs, MainForm IC-7760 devenue partielle ; Ui.cs ; main MainForm.cs liste Vue → ic.BeginEdit/EndEdit, événement EditEnded) : tous les éléments déplaçables / redimensionnables, annuler / rétablir, aligner, Valider / Réinit, disposition dans data\ic7760.ini (clé layout, ignorée si le nombre d'éléments change). FreeFlow / FreeTable gèlent les conteneurs auto-disposés ; fenêtre FrameWin + IMessageFilter pour les cadres et la souris. Non fait : Ajouter, éditeur de commande/couleurs, plans, copier-coller, supprimer.
- **IC-7760 panneau de droite** : liaison, CONNECTER, état, heure, « ? », « ⇅ », roue dentée et bouton VUE retirés (le bandeau commun les remplace) ; bouton ÉMISSION (PTT) plein panneau, vert au repos / rouge en émission (Btn.PttLook), clic droit = délai de sécurité (clé ptt.timeout.ic7760, PttGuard), MicRoute.AddItems, verrou Ctrl + clic droit ; potentiomètre AF : clic droit = RxAudio.AddItems (AfMenuHook) ; MicRoute.TxActive tient compte de l'émission IC-7760.
- **Paramètres > Réglages complémentaires IC7760** (Options.cs IcPage, OpenIc/IcActive) : couleurs du waterfall, couleurs de l'interface (OptionsForm.SelectPage sans menu gauche), réglages avancés (SetForm direct), monitoring CI-V direct (MonitorForm : bandeau 2 lignes, ascenseur horizontal, taille mini). Molette : réglage commun reporté sur Knob.WheelPct, défaut 1 % pour tous les postes (texte corrigé).
- **Vumètres IC-7760** : échelle Vd retirée, aiguille de 700 à 1010, puissance réglée en bas à gauche (hors émission), MET saute Vd ; Rig.Parse prend en compte 12 0n (antenne annoncée par le poste). ANT et MET ne sont pas lisibles par CI-V (manuel) ; BW l'est déjà.
- **Journal (LOG)** : JApp PlaceOnOwnerScreen : ouverture sur l'écran de la fenêtre de commande, taille mémorisée, plein écran conservé.
- Non essayé sur un vrai poste. Mémoires vocales T1–T8 : trame 28 00 nn conforme au manuel (cause à chercher côté poste : mode, message non enregistré, réponse FA ?).

## 2.21 — 2026-12-19

- **Ports réseau bloqués après une mise à jour** (nouveau src\NetUtil.cs NoInherit / StartNoInherit ; RemoteSrv.cs, CmdServer.cs, Share.cs, TciHost.cs ; src\Updater.cs Apply) : constaté sur la session de l'utilisateur : port 7821 en écoute au nom d'un PID disparu, nouveau programme en échec (messages télécommande Android et serveur de commande 7809, 15 reprises inutiles). Cause : sockets .NET héritables + script de mise à jour lancé avec UseShellExecute = false (poignées héritées, transmises au nouveau programme par start). Correctif : SetHandleInformation(HANDLE_FLAG_INHERIT, 0) sur chaque socket d'écoute (TCP et UDP de la télécommande) et script lancé avec UseShellExecute = true. Non vérifié par une vraie mise à jour (la 1re mise à jour vers 2.21 part encore de l'ancien code).

## 2.20 — 2026-12-19

- **IC-7760 : retour permanent sur ANT2** (src\ic7760\Rig.cs, tableau RxKeys) : 12 00 à 12 03 retirés des lectures périodiques ; la commande 12 sélectionne l'antenne même sans donnée (hypothèse non confirmée : le manuel ne décrit pas la réponse), ce qui ramenait le poste sur ANT2 toutes les ~0,5 s et annulait le bouton ANT. L'export/import des réglages (RadioDump/ApplyRadio, qui parcourent RxKeys) ne touche plus l'antenne. Non essayé sur un vrai poste.

## 2.19 — 2026-12-19

- **IC-7760 : bouton ANT 1 à 4** (src\ic7760\MainForm.cs groupe Émission en 252,132 ; src\ic7760\Rig.cs `AntSel`, `SelectAnt` ; src\ic7760\Ui.cs `Btn.ShiftLock`, `AnalogMeter.Ant`) : envoie `29 rx 12 0n flag` (manuel CI-V : 12 00 à 12 03 = sélection de l'antenne 1 à 4, donnée = RX ANT). Clic gauche = suivante, clic droit = menu, Maj + clic droit = verrou. Antenne affichée = dernière choisie (lecture de l'antenne active du poste non gérée, sémantique de la lecture inconnue). L'en-tête du cadran n'affiche plus « ANT 1 » en dur. Touche « ANT RX I/O » : `16 53` (avant `12 00`, qui sélectionnait l'antenne 1) ; `16 53` ajoutée aux lectures périodiques.
- **IC-7760 : audit complet des commandes CI-V contre le manuel officiel (mai 2025)** : modes PSK/PSK-R = 12h/13h (MainForm modes, VirtualRadio, Scope) ; scope : en-tête 27 00, `Fixed = p[5] != 0` (SCROLL-C/F envoient aussi les bords), `ScopeFixed = m != 0`, bord bas négatif (`EdgeFreq`) ; adresse CI-V par défaut B2 (Rig, MainForm, textes) ; `ScopeSetRef` multiple de 0,5 dB ; `ScopeSetSpan` ramené à l'une des 8 portées permises ; `SendCw` filtre les caractères ; largeur RTTY max index 31. Catalogue doc\civ\ic7760.civ : 374 entrées 1A 05 xx xx comparées au PDF, aucun écart. NB (16 22) : aucun défaut dans le code, cause de la panne signalée non trouvée. Non essayé sur un vrai poste. Non traités : attribution MAIN/SUB des réponses non préfixées après un refus FA, lecture de 16 65 et 16 5E, moyennage 1A 05 02 12 (max 2 ou 3 ?), largeur en FM.

## 2.18 — 2026-12-19

- **Clarifier, affichage Yaesu** (src\Radios.cs lignes IF des FTdx10 et Dual(), src\Ftdx5000.cs) : le groupe `fa` de la regex de IF; est renommé `fbase` (ignoré). IF; donne la fréquence du VFO sans l'écart du clarifier, FA; la fréquence affichée ; IF; écrasait FA; à chaque lecture = clignotement (FT-2000 : 3573000 / 3573200). Constaté dans dist\data\logs : FA = 3573200 en RX avec CLAR RX, 3573000 en TX.
- **Commandes CAT relues dans les manuels**. FTX-1 (manuel CAT 2508-C) : src\YaesuFam.cs (blocs `ftx1` avant Conforms : nb NL0, dnr RL0, pwr PC1, vm VM0, proc/meq PR, att RA0, clar CF001 ; `Ftx1Cat` après : retire att2/ipo2/nb2/dnr2, txsel FT, tunego AC003, tuner, scopem SS06, md0/md1 C4FM-DN/VW, os ARS, meter, sql/dnrl), src\CatalogsY2.cs (AS/AV/NB/NR/XT retirés, PC, SC, VM), src\YaesuFace2.cs (SC0), src\Widgets.cs (SH table FTX-1). Autres Yaesu : `Y3Cat` (bande 70, scopem, BY, notchf), FTdx101 SD 4 chiffres et RT/XT sans CF, IdAlt (src\Cat.cs, MainForm : ID alternatif non signalé), FT-450D sans comp/idd/vdd. Kenwood (Kenwood.cs, KwFace_kw1.cs, KenwoodExt.cs) : RIT RU;/RD;, TS-890/TS-2000, TS-990 modes G à N. Icom (IcomFam.cs `IcTstep`, `IcFix3`, IFace.cs, CivCatalogs2/3.cs ; ic7760\Rig.cs niveau de référence du scope) : tstep par poste, AGC, att, DATA OFF 1A0600, 07 C0/C1/D0/D1 de l'IC-7850/7851, RIT/XIT 21 retirés sur IC-7000/7100/7410. Non essayé sur de vrais postes. Non traités : anciens Kenwood, K2, FTdx9000 (manuel d'une autre édition), PROC/MIC EQ des FT-710/991A/1200/3000, AGC IC-7600 (rapports contradictoires).
- **IC-7760 : menu Liaison réduit** (src\MainForm.cs : IfaceAll, IfaceOk, RefillIface, IfaceIdx, IfaceSet) : IC-7760 = Port COM, Poste virtuel, LAN Icom ; les autres postes n'ont pas LAN Icom. Tous les anciens `cbIface.SelectedIndex` passent par IfaceIdx (index logique).
- **IC-7760 : liaison LAN Icom** (nouveaux src\IcomLan.cs `IcomLanLink`, src\IcomLanDlg.cs, src\ic7760\LanLink.cs adaptateur vers `IC7760.ILink` ; MainForm.IcConnect branche i==5, ic7760\MainForm.cs `SetLan`) : UDP 50001 (contrôle : poignée de main, ping, connexion login 0x80, jeton 0x40 renouvelé 60 s, demande de flux 0x90), 50002 (CI-V : ouverture 0x16, trames 0xc1), 50003 (audio : seulement la poignée de main). Mot de passe encodé par table de 95 entrées (vérifiée = 95). Compte mémorisé : iclan.user, iclan.pass (DPAPI via Ts890Net). Adresse CI-V par défaut B2. **Jamais essayé sur un vrai IC-7760** (écrit d'après la spécification du protocole).
- Essais : compilation OK ; sélection des postes (25 postes construits sans exception par réflexion) ; autotest complet sur copie isolée lancé, résultat indiqué dans REPRISE.md.

## 2.17 — 2026-12-18

- **Fermeture pendant une sauvegarde** (src\journal\DbBackup.cs : compteur running dans One / Restore, OnQuit, WaitRunning) : OnQuit lance la sauvegarde de sortie (mode « à la fermeture ») dans un fil puis attend tout ce qui tourne, avec un encart « Sauvegarde en cours, veuillez patienter… » (Application.DoEvents, 30 min au plus), avant Embedded.Stop. Autotest : bloc ajouté dans src\journal\JournalTest.cs (table de 600 000 lignes, OnQuit appelé pendant One : attente 3,3 s, .sql complet, encart photographié ; sans sauvegarde en cours : aucun délai).
- **com0com sous Windows 11** (src\Com0Com.cs : BlockedCode, AuthorizeDriver, RunAdminCode ; src\ShareDlg.cs : appels après Install et quand CreatePair échoue) : BlockedCode lit Win32_PnPEntity ROOT\COM0COM\* (codes 37/38/39/52) ; AuthorizeDriver pose une question Oui/Non puis lance en administrateur `CiTool --remove-policy {8F9CB695-5D48-48D6-A329-7202B44607E3}` (Sysnative si processus 32 bits), propose `shutdown /r /t 15`. CiTool absent : message. Texte d'erreur de CreatePair : plus de conseil de couper l'intégrité de la mémoire. Même logique que PartageCOM 1.06 (ADR-0019). NON essayé sur un vrai Windows 11 (poste de dev = Windows 10 : BlockedCode = 0, CiTool absent).

## 2.16 — 2026-12-18

- **Permutation classique ↔ Portable** (src\MainForm.cs : Handover, HandoverLater, HandoverConnect, champ wantConn) : 1er essai de connexion du jumeau après 350 ms, 12 essais sur ~8 s (avant : 4 sur 2,8 s) ; statut visible et trace CatLog en cas d'échec ; wantConn = jumeau qui doit se connecter, ce qui permet un retour rapide au poste d'origine (avant : Handover exigeait que l'ancien soit connecté, d'où plus aucun poste connecté). Cause exacte des ratés signalés non confirmée (hypothèses : COM tenu > 2,8 s, retour rapide ; le partage de port est réglé par poste et n'est pas copié d'un jumeau à l'autre). Essayé en virtuel isolé avec l'action temporaire twinq (aller au jumeau, revenir 120 ms après).

## 2.15 — 2026-12-17

- **Journal vide : ancienne base retrouvée** (src\journal\JApp.cs, FindOldData / OldDataNotice / Recover) : au démarrage, sans base réglée, recherche d'un autre dossier data (%APPDATA%\HamRadioLink, dossiers voisins, Bureau, Documents, Téléchargements) avec settings.ini contenant db.host / setup.done ou un mariadb\data ; message une fois par dossier (clé old.warned) ; Oui = Recover : fusion de settings.ini (sauvegarde settings-avant-recuperation.ini), copie des dossiers (existant différent gardé en .avant), relancer ensuite. Non essayé en réel.
- **Sauvegarde du journal sans mysqldump** (src\journal\DbBackup.cs, OneBuiltin) : le moteur MariaDB intégré ne contient pas mariadb-dump ; si FindDump() est nul, HamRadioLink écrit lui-même le .sql (SHOW CREATE TABLE + INSERT par 200, via MySqlClient). Essayé en isolé (autotest HRL_ONLY=journal, HRL_ENGINE, test.nosystem) : sauvegarde puis restauration = 3 QSO. Les colonnes binaires ne sont pas garanties.
- **Étalonnage du ROS** (src\MeterCal.cs, SwrCalDlg) : avertissement rouge, rester en émission jusqu'au clic sur « OK : relever » ; messages et aide reformulés.

## 2.14 — 2026-12-17

- **Paramètres > Rechercher un réglage…** (entrée 21 de OptionsDlg) : champ de saisie + liste au fil de la frappe ; l'index est fabriqué une fois en construisant chaque page (textes des étiquettes, boutons, cases) ; mots en début de mot, sans accent ni casse ; clic ou Entrée = ouvre le menu et fait clignoter le contrôle. Code : src\Options.cs (ShowPage, SBuild, SearchPage). Variable de test HRL_OPTSEARCH.
- **Vumètre SWR, tous les postes** (HMeter, id swr, src\Widgets.cs) : moyenne glissante ~0,7 s (minuterie 80 ms) ; lecture ignorée si la puissance (po) est quasi nulle ; texte = valeur moyenne (plus la crête retenue) ; en émission avec lecture reçue, la 1re diode reste allumée quand le ROS vaut 1. Non vu en émission réelle.

## 2.13 — 2026-12-17

- **Écoute sur le PC coupée pendant l'émission** (tous les postes) : case « Couper l'écoute sur le PC pendant l'émission » dans le clic droit sur le volume, réglage par poste, décochée par défaut. Rampe de 10 ms, rien envoyé au poste ; dépend de la lecture de l'état d'émission du poste. Code : src\RxAudio.cs (TxState, TxCut), src\RigMonitor.cs (TxMute), src\MainForm.cs. Non essayé sur un vrai poste.

## 2.12 — 2026-12-17

- **Ampli BF de l'écoute sur le PC** (clic droit sur le volume, ex. Xiegu G90) : menu déroulant de **0 à +100 dB** par pas de 5 (avant : 0 à +20 dB). Gain calculé en virgule flottante, limiteur doux conservé ; au-delà d'environ +40 dB le souffle domine (entrée son 16 bits). Code : src\RxAudio.cs (AmpDb, menu), src\RigMonitor.cs. Non essayé à l'oreille.

## 2.11 — 2026-12-17

- **Postes « Portable » pour tous les postes** (face smartphone en portrait) : chaque poste, sauf TCI, FTdx5000 F9PK et les copies de poste, a un jumeau « … Portable », construit sur le modèle du poste « FTX-1 (importé) » (mêmes emplacements ; seulement les commandes qui existent sur le poste ; trous comblés par des commandes de la vue normale s'il y a de la place). Classés par ordre alphabétique. Clés : `<poste>-portable` (anciennes clés ftx1p, ft2000p, ftdx10p, ft991ap, ftdx5000p, ft950p conservées). Code : `src\Ftx1PortableDef.cs`, modèle `src\Ftx1Portable_data.cs` (généré, ne pas modifier à la main).
- **Alignement** : touches de même forme = mêmes dimensions ; grille de 6 colonnes de 77 points, lignes de 39 points, pas 78 × 40, **1 point d'écart** ; bandes en lignes de 6 ; rangées de 7 à 9 touches à largeurs égales ; aucun chevauchement (contrôle ajouté à la vérification de cohérence, 126 postes Portable).
- Grand S-mètre par défaut ; le passage VFO A → B change l'affichage de la fréquence (VFO-B) ; la touche **5** met le poste sur **5,357 MHz USB** s'il n'a pas la bande 5 MHz (sinon simple changement de bande).
- **Classique ↔ Portable** : passer d'un poste connecté à son jumeau déconnecte l'ancien et connecte le nouveau (nouvelles tentatives si le port COM est encore occupé) ; la case AUTO suit le poste utilisé. Au lancement, si le poste mémorisé n'est pas en connexion automatique, le poste connecté est affiché.
- Ouverture du programme : liste des postes construite une seule fois (recherche des places libres accélérée).
- **Nouveau : Paramètres > Heure de l'ordinateur (GPS FTX-1)** : règle l'horloge de Windows sur celle du FTX-1 (module GPS FGPS-5, « GPS TIME SET » = AUTO) par les commandes CAT `DT0;` (date) et `DT1;` (heure locale du poste), toutes les 5 à 120 minutes, fuseau du poste réglable, boutons **Tester** (sans rien modifier) et **Synchroniser maintenant**. Windows exige les droits d'administrateur : bandeau rouge si HamRadioLink n'est pas lancé en administrateur. Fichier `src\GpsTime.cs`. Précision environ 1 s. Non essayé sur un vrai FTX-1 avec FGPS-5.
- Non essayé sur de vrais postes : les vues Portable (hors FTX-1, FT-2000, FTdx10 déjà vues au poste), le changement de poste au téléphone.
## 2.10 — 2026-12-16

- Nouveau bouton **ANT 1 / ANT 2** sur la face du **Yaesu FTX-1** classique, à droite du voyant SPLIT, sous le S-mètre (déjà présent sur le FTX-1 Portable) : menu 03-07-04 « HF ANT SELECT » (manuel CAT FTX-1 2508-C) ; il affiche **ANT 1** ou **ANT 2**, un clic bascule. Non essayé sur un vrai poste.
- Touches à choix sans titre : la valeur est **centrée** dans toute la touche (vues FTX-1 classique et Portable).
- **T-CALL 1750 Hz validé** en émission réelle.

## 2.09 — 2026-12-16

- Le poste s'appelle **Yaesu FTX-1 Portable** (comme celui du dessus, suivi de Portable).
- **Télécommande** : le bouton « Poste » du téléphone propose, en plus des postes ouverts, le poste « jumeau » de chacun (même nom suivi de « Portable », ou l'inverse) : passage de FTX-1 à FTX-1 Portable sans ouvrir l'autre dans HamRadioLink. Aucun autre poste n'est offert ; les postes connectés restent connectés. Non essayé sur le téléphone.

## 2.08 — 2026-12-16

- Nouveau poste en dur **FTx1 Portable** (liste des postes, juste après Yaesu FTX-1) : face smartphone (portrait) du FTX-1 avec touches de bande, de mode et de VFO, et deux touches ajoutées : **ANT 1/2** (à côté de SPLIT ; réglage de menu « HF ANT SELECT », manuel CAT FTX-1 2508-C) et **T-CALL** (à côté de MÉMOIRES). Mémoires, menu, VOX et égaliseur du micro se comportent comme ceux du FTX-1.
- Touche **T-CALL** (FTX-1 et FTx1 Portable) : salve de **1750 Hz** (ouverture de certains relais) jouée sur la carte son d'émission du poste ; le poste n'a pas de commande CAT pour son T-CALL. Clic droit : émission par **PTT (CAT)** ou **VOX du poste**, durée (0,5 à 3 s), niveau (5 à 60 %, 15 % par défaut). Non essayée en émission réelle ; ANT 1/2 non essayée sur un vrai poste.

## 2.07 — 2026-12-16

- Fenêtre **Mémoires** : bandeau « Chargement des mémoires en cours, patientez… » pendant la lecture ; lecture **une seule fois par lancement** de HamRadioLink et par poste, la liste réapparaît aussitôt à la réouverture dans la même session (« Relire les mémoires » force la relecture ; fermer pendant la lecture n'enregistre rien).
- Sur le téléphone, un appui sur une mémoire la charge dans le poste (réaction à l'appui, le clic relâché n'étant pas produit par le tactile). Non essayé sur le téléphone après cette correction.

## 2.06 — 2026-12-16

- Fenêtre **Mémoires** : un simple clic (ou un appui sur le téléphone) charge la mémoire dans le poste (plus de double clic) ; la liste ne clignote plus à la relecture (remplacée d'un coup, sélection et défilement conservés).
- **Port COM fixe** : le port choisi pour chaque poste reste affiché et mémorisé même absent (poste éteint, USB débranché), jamais remplacé par celui d'un autre poste ni par un port vide ; « Actualiser la liste des ports COM » le garde ; il ne change que si vous le changez.
- **Égaliseur du micro** (clic droit sur MIC EQ) : une copie de poste (« u-… ») se comporte comme son poste d'origine.
- **Télécommande** (PhoneHamRadioLink 1.13) : les listes des fenêtres défilent d'un doigt (appui bref = choisir la ligne) ; les menus déroulants des organes et les listes déroulantes des fenêtres (préréglages de l'égaliseur 10 bandes) restent dans l'image, à leur place, au lieu d'une grande boîte de choix ; plus de 20 choix = petite liste du PC. Essayé sur le téléphone : égaliseur 10 bandes et préréglages ; non essayés : menus déroulants des organes, port COM avec un vrai poste éteint.

## 2.05 — 2026-12-16

- 

- Journal, envoi aux services en ligne : l'envoi automatique d'un contact qui arrive n'attend plus la fin d'un envoi manuel (ex. 5000 QSO). Un seul lot à la fois vers les services, l'envoi automatique est prioritaire : l'export manuel se met en pause entre deux lots (message dans la fenêtre d'envoi), puis reprend.
- Fenêtre Export / import d'un poste : **Copier ce poste sous un nouveau nom…** (copie complète : face, commandes CAT, disposition, commandes ajoutées, réglages annexes, paramètres ; redémarrage), **Supprimer cette copie** ; l'export d'une copie contient tous ses réglages et l'import d'un tel fichier recrée le poste (clé « u- », jamais un poste officiel écrasé). Non essayé à l'écran.

## 2.03 — 2026-12-14

- Outils > Services en ligne : le « Port personnel » de HamQSO est masqué (points) comme un mot de passe.

## 2.02 — 2026-12-14

- Journal, clic droit : « Sélectionner 4500 contacts vers le passé » à partir du contact cliqué (compris), puis l'affichage se place sur la dernière ligne sélectionnée, au milieu.
- Journal, Aide > Rechercher une rubrique... : index des menus et mots-clés, liste resserrée à chaque frappe, Entrée ou double-clic ouvre la rubrique ; non essayé à l'écran.

## 2.01 — 2026-12-14

- Journal, Outils > Services en ligne : service **HamQSO** après eQSL (UDP à sens unique, un paquet ADIF par QSO vers udp.hamqso.app sur le port personnel de l'appli HamQSO, sans clé ni mot de passe, aucune confirmation d'arrivée, 30 QSO par minute au plus), bouton Aide, colonne « HamQSO sent », menus d'envoi et de marquage ; non essayé sur un vrai compte.
- Télécommande Android : nouvelle tentative chaque seconde pendant 15 s si le port est encore tenu par l'ancienne instance.
- Nettoyage QRZ : l'Edge lancé ne garde plus les ports d'écoute de HamRadioLink ouverts après sa fermeture (message « Serveur de commande impossible »). Texte de ce message corrigé.

## 2.00 — 2026-12-13

- Journal, Outils > Services en ligne : ligne du bas fixe (« Service en ligne : » Ajouter / Supprimer, OK, Annuler), seul le haut défile. Ajouter crée un service en ligne personnel : nom, adresse http(s), POST ou PUT, corps formulaire / JSON / fichier ADIF joint / texte brut, balises {CALL} {USER} {PASS} {KEY} {ADIF} {COUNT} {VERSION} (adresse, corps, en-têtes), authentification aucune / Basic / jeton Bearer / clé dans un en-tête, indicatif, identifiant, mot de passe, clé API, réponse de succès et d'échec, QSO par envoi, pause. Modifier règle chaque service ajouté ; seuls ces services se suppriment. Coche par service pour afficher la colonne « nom sent » (décochée au départ, derrière les colonnes existantes) ; menus d'envoi et de marquage ; non essayé sur un vrai service.
- DX Cluster, configuration : les pays choisis (hors continents cochés) sur une ligne séparés par « - » avant les cases de continents (et dans le menu clic droit de la réglette).
- DX Cluster, fenêtre « Tester » : élargie, cases et bouton Supprimer (jamais les clusters fournis), durée depuis laquelle un cluster ne répond pas d'après le test précédent.
- Cases RTS / DTR de la liaison COM : coche verte visible (elles restaient blanches) et effet immédiat sur la liaison ouverte du poste affiché.

## 1.99 — 2026-12-12

- DX Cluster, fenêtre de configuration refaite : quatre listes déroulantes sur une même liste de clusters (cluster actif, second cluster connecté en même temps, secours 1, secours 2) ; voyant devant chacune (gris déconnecté, vert connecté, rouge refus ou perte, raison au survol) ; boutons Connecter, Déconnecter, Ajouter, Modifier, Supprimer, Tester ; reconnexion automatique toutes les 15 à 90 s (pas de 15).
- DX Cluster : 10 clusters publics fournis d'office (F4IAA, W3LPL, VE7CC, K1TTT, NC7J, AE5E, HamQTH, DXFun, WA9PIE, DXSpots), toujours présents dans les listes, non supprimables (login modifiable).
- DX Cluster : deux clusters connectés ensemble ; en bas du journal un bouton par cluster connecté (aucun bouton si aucun cluster), clic = défilement de ce cluster (liseré rouge = celui affiché), clic droit = menu. Connecter et Déconnecter demandent lequel quand il y en a deux. Au redémarrage les mêmes clusters sont reconnectés (sauf déconnexion voulue). Un cluster ne peut pas être choisi deux fois.
- DX Cluster : les secours servent indifféremment aux deux clusters (un secours déjà pris par l'autre est sauté) ; quand tous les clusters échouent, l'attente entre deux tours double (jusqu'à 10 min) au lieu de harceler les serveurs.
- DX Cluster : bouton « Rechercher de nouveaux clusters... » (annuaire public de clusters telnet, test de connexion, seuls les joignables sont proposés ; jamais automatique), bouton « Tester... » (chaque cluster répond-il encore ? rien n'est envoyé), case « Recherche automatique » (essai des autres clusters de la liste si le cluster et ses secours sont injoignables).
- DX Cluster : filtre des spots selon le continent (EU, NA, SA, AS, AF, OC, AN) et/ou le pays DXCC de l'expéditeur du spot (seulement les Européens, seulement les USA… ; les stations spottées restent de n'importe où), dans la configuration et par clic droit sur la réglette ; appliqué aussi au bargraphe d'activité des bandes.
- DX Cluster : le texte d'état en bas de la réglette n'est plus coupé (hauteur selon le texte).
- Envoi aux logs en ligne : quand un service rejette un contact en citant l'indicatif (invalide, inconnu…), l'indicatif est noté dans `data\rejets\indicatifs-rejetes-<service>-<date>.txt` (séparés par des virgules, sans doublon) pour informer le gestionnaire du service. QRZ.com, HRDLog.net, HamQTH, World Radio League, eQSL ; pas Club Log (réponse par lot).

## 1.98 — 2026-12-11

- Toutes les fenêtres du logiciel (Moniteur CAT, spectre, alertes, serveur…) se rouvrent à la taille et sur l'écran de leur dernière fermeture (WinPlace.cs, clés wp.*).
- Menu du FTdx101 : la colonne « Signification » donne maintenant la fonction détaillée de chacun des 193 menus (valeurs possibles, réglage par défaut, description), d'après le manuel d'utilisation, avec le signe ⚑ pour les écarts dus aux mises à jour du poste (MenuY101Desc.cs).
- Menu du FTdx101 : listes de valeurs corrigées (CS DIAL avec LEVEL, langue du clavier, égaliseurs paramétriques, TUNER SELECT, PSK TONE, DATA SHIFT, SHIFT FREQUENCY, DECODE AFC RANGE, CONTEST NUMBER 1 à 9999, noms).
- FT-2000 : nouvelle case dans Paramètres > Réglage Width / CONT / RF PWR, « Limiter le TX BPF à 50-3000 en USB / LSB ». Cochée, la position 50-4000 disparaît du TX BPF en USB et LSB tant que la touche FT8/FT4 est éteinte, et si le poste était sur 50-4000 il repasse automatiquement sur 50-3000.
- Étalonnage Width / CONT : un point tous les 50 Hz (au lieu de 100 Hz ; CONT : 100 à 4000 Hz, Width CW : 25 puis 50 à 2000 Hz), « Passer » saute les valeurs que le poste n'a pas. L'étalonnage de CONT affichait à tort « RF PWR … en W » : il demande maintenant « bouton CONT … en Hz ». La liste des points relevés n'affiche que les six derniers.
- Touche FT8/FT4 enclenchée : le passage en LSB (et DATA-L / PKT-L) est refusé tant qu'elle est active (USB, DATA-U… restent possibles) ; l'événement est noté dans le journal CAT.
- Menus FT-891, FT-710, FTdx1200, FTdx3000 et FTX-1 : la colonne « Signification » donne la fonction détaillée de chaque menu (valeurs possibles, réglage par défaut, description), d'après les manuels d'utilisation ; le signe ⚑ marque les écarts entre manuels ou dus aux mises à jour. Listes de valeurs corrigées (coquilles et restes de texte du manuel CAT : FT-710, FTdx1200, FTX-1, FTdx3000) ; FTdx3000 : 19 menus manquants ajoutés (rotor, balise, gains micro MCVR, porteuses LSB/USB, fréquences fixes du scope), FTdx3000 177 = TX MAX POWER.
- Paramètres > Touche FT8/FT4 : coche « Mode numérique sur VFO A » (touche active : si le poste est sur le VFO B, retour automatique sur le VFO A) et réglage « Vérifier les réglages toutes les x minutes » (5 par défaut, 0 = jamais). Si la touche était active à l'arrêt, ses réglages (mode, TX BPF, WIDTH, SHIFT, NOTCH…) sont vérifiés au démarrage, puis à l'intervalle choisi ; un réglage qui a changé est remis en place (l'état d'avant la touche reste mémorisé).
- Fréquences VFO A / VFO B : le VFO sélectionné est toujours cerclé de jaune, B comme A, sur tous les postes. FT-2000 : le rouge d'émission est sur le VFO d'émission (FT0 = A, FT1 = B) et non sur le VFO sélectionné en réception (émission sur B avec A sélectionné : B rouge, A jaune). Vérification FT8/FT4 : WIDTH et SHIFT comparés en nombres (un SHIFT « +0000 » n'était pas reconnu comme zéro).
- FT-2000 : le contour jaune des fréquences suit le VFO d'émission (FT0 = A, FT1 = B) : après un clic sur VFO B, le contour de A ne revient plus quand le poste renvoie VS0 alors que l'émission reste sur B.
- Fréquences VFO : le clavier à l'écran ne s'ouvre plus par un clic à côté des chiffres ; il s'ouvre par un double clic ou un clic droit SUR les chiffres. FT8/FT4 + « Mode numérique sur VFO A » : FT-2000, si l'émission est sur B (FT1) alors que le VFO A est sélectionné en réception, le poste repasse aussi sur A (VS0 + FT2).

## 1.97 — 2026-12-10 (regroupe 1.96)
- Serveur de commande > onglet Android / Web : bouton « Tester et trouver les réglages » en bas. Il essaie les adresses IP de ce PC avec le port saisi puis 7820 / 7822, et indique quoi saisir dans PhoneHamRadioLink (adresse, port, sans TLS) et WebHamRadioLink (adresse ou nom DDNS, port TLS), l'adresse publique, la redirection de port et la cohérence du nom DDNS.
- Télécommande : découverte sur le réseau local. Un client non connecté envoie « HRL? » en diffusion UDP au port 7823 ; HamRadioLink répond « HRL1, port clair, port TLS, nom du PC » (aucun secret). Le client n'a plus à scanner les adresses.

## 1.79 — 2026-12-09
- FT-2000, touche BEACON : clic = de l'intervalle indiqué à 000 (arrêt) et inversement ; clic droit = intervalle de 1 à 690 s (réglage Cfg "beacon.ft2000", 10 s par défaut), affiché en petit sous le nom (Widgets.cs HBtn.BeaconBtn / BeaconAsk / BeaconApply). Non essayée sur le poste.

## 1.95 — 2026-12-09
- Traductions : les textes du spot cluster du journal (Envoyer sur le cluster, indicatif, fréquence en kHz, commentaire, messages d'erreur, « Cluster : ») sont traduits dans les 22 langues du journal (TrData.cs, 9 textes x 22 langues). Les autres textes récents (Paramètres, télécommande, égaliseur, programmes au démarrage) sont dans la partie principale du programme, qui n'est écrite qu'en français : rien à traduire.

## 1.94 — 2026-12-09
- Égaliseur audio 10 bandes (clic droit PTT / volume AF) : bouton « Enregistrer… » = nom libre (24 caractères) donné au réglage des 10 bandes, 10 préréglages personnels au maximum (même nom = remplacé), bouton « Supprimer… » (menu des préréglages personnels). Ils s'ajoutent à la fin de la liste « Préréglage… », après les 6 d'origine, communs à l'émission et à la réception (settings.ini : fxpre.n, fxpre.<i>.nom, fxpre.<i>.g). Compilé, fenêtre non regardée à l'écran.

## 1.93 — 2026-12-09
- Télécommande : TOUTES les fenêtres visibles de HamRadioLink sont diffusées aux clients « W » : fenêtres WinForms (ids connus ampli, ampligest, cat, menu, meq, journal, qso ; « j:<Type> » pour le journal ; « f:<Type> » pour les autres, y compris réglages et affichage) et fenêtres natives (Ouvrir / Enregistrer sous / dossier, boîtes de message : id « n:<classe>:<titre> »). La liste noire de la 1.92 est supprimée. Souris rejouée sur la fenêtre fille la plus profonde, clavier sur la fenêtre au focus (Entrée, Tab, flèches traitées comme dans un dialogue), fermeture par « B » 0 (jamais le journal). Un client ne peut OUVRIR que l'ampli, le moniteur CAT et le journal : jamais un sélecteur de fichier. Le moniteur CAT reste sans saisie. Essayé : moniteur CAT et liste sans fenêtre parasite sur la copie virtuelle ; boîtes de message et sélecteurs de fichier NON essayés (peuvent ne pas réagir à la souris rejouée).

## 1.92 — 2026-12-09
- Télécommande : toutes les autres fenêtres du journal (ajout de QSO, recherche, cluster, confirmations, y compris modales) sont diffusées avec l'id « j:<NomDuType> » (images G, liste L, souris N, clavier X). Restent refusées : base de données, moteur, mots de passe et envois en ligne, ports, rotor, sauvegardes, apparence. Compilé, non essayé avec un client.

## 1.91 — 2026-12-09
- Paramètres (roue dentée) > « Programmes au démarrage » (après Fenêtres survolées) : liste de programmes lancés en même temps que HamRadioLink (cases à cocher, dans l'ordre de la liste). Boutons : Ajouter un programme (exe, raccourci, bat), Raccourcis proposés (bureau + menu Démarrer, avec filtre et sélection multiple), Retirer, Lancer maintenant ; délai entre deux programmes (2 s par défaut). Un exe déjà ouvert n'est pas relancé ; rien n'est lancé sur la copie de test (--virtual). Réglages Cfg startup.n / startup.i.path / startup.i.on / startup.delay ; src\Startup.cs. Compilé ; page non regardée à l'écran, lancement réel non essayé.

## 1.90 — 2026-12-09
- Télécommande : « B » [journal][1] ouvre le journal sur le PC (jamais l'assistant de premier démarrage) ; nouvelle fenêtre « qso » (fiche de contact) ; clavier « X » [idLen][id][touche spéciale 1 octet][texte UTF-8] rejoué sur le contrôle qui a le focus (texte = WM_CHAR ; spéciales : 1 Entrée, 2 Tab, 3 Retour arrière, 4 Suppr, 5-8 flèches G/D/H/B, 9 Début, 10 Fin, 11-12 page haut/bas, 13 Maj+Tab), accepté seulement pour « journal » et « qso », jamais pour le moniteur CAT. Compilé ; ouverture du journal et frappes non essayées (journal non configuré sur la copie de test).

## 1.89 — 2026-12-09
- Serveur de télécommande, deux ajouts compatibles (les anciens clients, dont l'application Android, ne changent pas) : l'info I annonce « wins=1 » et « res=1 ».
- Fenêtres annexes (client « W » 1/0) : le serveur envoie « L » (liste id<TAB>titre), « G » (idLen, id, JPEG), « D » (fenêtre fermée). Le client envoie « N » (idLen, id, 11 octets d'un toucher « T ») et « B » (idLen, id, 1 ouvrir / 0 fermer). Liste blanche : ampli, ampligest, cat (moniteur CAT : défilement et cases seulement, ni saisie ni envoi), menu, meq, journal (jamais fermé à distance). OFF, ROS (balayage) restent refusés ; menu et MicEq passent pour un client qui a activé « W ».
- Résolution adaptative (client « J » : largeur max short BE, 0 = réelle ; qualité 1 octet, 0 = auto) : un encodage par réglage distinct ; en auto, 5 paliers (50/50, 50/68, 75/68, 100/68, 100/85 % de largeur/qualité) pilotés par le temps d'écriture de la dernière image, départ bas, descente rapide, montée lente avec hystérésis. Sans « J » : 1500 px, qualité 68 comme avant. Les images « G » suivent le même réglage.
- Essayé avec un client de test sur la copie bt-wf --virtual (ouverture / fermeture / molette du moniteur CAT, J auto et 800 px). Jamais essayé avec un vrai client WebHamRadioLink ni une vraie liaison lente.

## 1.88 — 2026-12-09
- Publication groupée 1.75 à 1.88 (voir sections dessous). Derniers changements : FT-2000 A/B et clic VFO = FT2/FT3 + VS (Rig.cs Set) ; BEACON 1-240 s ; fenêtres de saisie non bloquantes (Prompt.Ask avec propriétaire, boucle DoEvents) ; MainForm.OnClosing ferme les autres fenêtres sauf namespace Journal ; AcomModel.For = modèle choisi, journal CAT « modèle annoncé » (cas ACOM 500S affiché 1400S dès l'émission, cause réelle non établie).

## 1.78 — 2026-12-09
- FT-2000 : touche BEACON après KY 5 = menu 018 CW BEACON (EX018 + 3 chiffres : 000 arrêt, 001-255 s ; allumé envoie 010, tout intervalle non nul compte comme allumé). Radios.cs. Non essayée sur le poste.

## 1.77 — 2026-12-09
- STOP (voix) envoie PB00 puis TX0 : coupe la phonie (validé sur FT-2000). Touche ESSAI « STOP CW » (KR0 puis KR1) essayée sur FT-2000 : sans effet, RETIRÉE. Cause : aucune commande d'arrêt CW dans les manuels CAT Yaesu (seul le FT-710 a KY P2 = 0) ; rappuyer sur KY n par CAT ne coupe pas. Radios.cs (deux faces), pas encore sur le FTdx5000 ni les faces ya1 / ya2. Résultat à vérifier sur le poste.

## 1.76 — 2026-12-09
- Journal : clic droit sur un contact (liste et anciens contacts de la fiche) > « Envoyer sur le cluster... », et bouton SPOT en bas entre le bouton du cluster et Alerte (Cluster.cs : SpotForm, DxCluster.SendSpot, flux curStream). Envoie « DX <kHz> <indicatif> <commentaire> » par la connexion telnet du cluster. Textes nouveaux non traduits (français par défaut dans les autres langues). Jamais essayé sur un vrai cluster.

## 1.75 — 2026-12-09
- Touches mémoire KY 1-5 (CW) et VOIX 1-5 (PB1-5) : clic droit = description de 10 caractères au plus, en petit centrée sous le nom (Widgets.cs HBtn.MemBtn / MemNoteAsk, réglage Cfg "note.<poste>.<touche>", préfixe "note." ajouté à Options.rigPrefixes donc exporté / importé avec le poste). Ctrl + clic droit = verrou comme avant. Pas encore fait : mémoires voix Icom (rangée vmem, T1-T8). Compilé, non regardé à l'écran.

## 1.74 — 2026-12-09
- FTdx10 : la touche FT8/FT4... recouvrait la dernière case des modes. La grille des modes (15 modes sur 2 rangées) garde maintenant 8 colonnes identiques (NoStretch) : les cases de RTTY-U à DATA-FM-N rétrécissent et FT8/FT4... occupe la 16e case, à la même taille. Vérifié à la compilation seulement, pas encore regardé à l'écran.

## 1.73 — 2026-12-08
- com0com : Com0Com.ReservedNumbers lit la base des noms COM de Windows (HKLM\SYSTEM\CurrentControlSet\Control\COM Name Arbiter, valeur ComDB, un bit par port) ; FreeList / FreeNumbers n'offrent plus ces numéros. CreatePair : si setupc répond « already logged as in use », la moitié de paire créée est retirée et le message explique quoi faire. Cas d'Eric F4MGP (Windows 11 25H2, COM20 réservé, sortie « CNCA0 PortName=COM19 … Install not completed »). Non essayé chez lui.


## 1.72 — 2026-12-08
- Mise à jour / raccourcis : Updater.FixShortcuts (appelé avant CleanOld au démarrage, Program.cs) remet sur le programme en cours tout raccourci (bureau, bureau commun, menu Démarrer) qui vise un autre HamRadioLink*.exe du même dossier. Cause supposée des raccourcis « effacés » : Windows redirige le raccourci vers l'ancien exe renommé par la mise à jour, CleanOld le supprime, le raccourci devient cassé. Essayé avec un raccourci d'essai ; l'hypothèse n'est pas prouvée.
- Aide : la mise à jour garde le nom du fichier (HamRadioLink-1.63.exe peut être la 1.71) ; conseil : le nommer HamRadioLink.exe.


## 1.71 — 2026-12-08
- Serveur de commande : touche MONI (`get buttons`, `get / set button-select MONI`), demandée par SDRLink (monitoring coupé pendant l'écoute du poste sur le PC) ; validée sur un vrai FT-2000. (Version 1.70 non publiée, incluse ici.)
- Serveur de commande : option « Commandes étendues » (case dans la fenêtre Serveur, `srv.ext`, désactivée par défaut) : `get ext-buttons`, `get ext-sliders`, `get / set button-select <ID>`, `get / set ext-slider <ID>`. Exclus : TX/MX/PTT, TUNE, tuner (AC), ampli, puissance (PC), menus (EX), marche/arrêt (PS), touches cachées / locales / verrouillées, postes CI-V. CmdServer.cs (ExtOk / Ext / ExtList), ServerDlg.cs, test SelfTest série srv (68 vérifications).
- Journal : infobulle du bouton « mise à jour » traduite dans les 22 langues (TrData.cs régénéré par _hors-github/trad/gen.ps1, clé ajoutée à keys-b.txt et aux <code>-b.txt).


## 1.69 — 2026-12-08
- Journal, fenêtre d'ajout d'un contact : le bouton « mise à jour » à droite de « Start » devient un bouton Windows classique avec l'icône système « Actualiser » (retour de l'utilisateur : la flèche dessinée n'était pas esthétique).
- Journal : la fenêtre (sans bordure, barre de titre dessinée) gagne le style redimensionnable + suppression du cadre natif (WM_NCCALCSIZE) : l'accrochage Windows fonctionne (bord haut = plein écran, côtés = moitié). MetalFrame.cs, QsoForm.cs.

## 1.68 — 2026-12-08
- Bandeau du haut : les rangées sont remontées tout en haut de la fenêtre (l'en-tête passe de 82 à 76 px, la face est un peu plus grande), « Poste » devient « Radio », les cases des radios ouvertes restent sur la ligne de « Vue » tant qu'il y a la place (jusqu'à la colonne Liaison), puis passent à la ligne, chaque case de la rangée du dessous se plaçant pile sous celle de la rangée du dessus (mêmes colonnes) ; l'IC-7760 connecté (même en virtuel) reste dans le bandeau ; les deux icônes de scindement vertical / horizontal sont fixes, juste derrière le menu « Vue ».
- Fenêtre « Radio » plus haute que ses proportions (écran maximisé) : la face s'étire en hauteur (jusqu'à 25 %) au lieu de laisser des bandes vides en haut et en bas.
- Journal, fenêtre d'ajout d'un contact : carré « ↻ » (mise à jour) à droite de « Start » : un clic met l'heure en cours (UTC), comme F2.
- Aide et message d'erreur : cas « Code 52 » de com0com (Windows bloque le pilote : intégrité de la mémoire, désinstallation propre, démarrage sécurisé).

## 1.67 — 2026-12-08
- FTdx5000 (face F9PK et face classique) : le menu du poste suit sa mise à jour. Un menu a été ajouté, le **112 APF WIDTH** (largeur du filtre audio de crête : S.NARROW / NARROW / MEDIUM / WIDE), et tous les suivants sont décalés de 1 par rapport au manuel CAT d'origine (176 menus) : le menu 176 de HamRadioLink est le 177 du poste. Table de 177 menus (noms, valeurs, fonctions) ; commandes corrigées : NOTCH LARG. EX115, VOX SOURCE EX175, EXT-GND PA EX173, égaliseur micro EX152 à EX169. Source : manuel d'utilisation à jour (177 menus).
- Bandeau du haut : « Poste » devient « Radio » ; les boutons des radios ouvertes passent à la ligne sous « Vue » quand ils sont nombreux (les rangées sont remontées tout en haut de la fenêtre (plus aucune ligne perdue : l'en-tête passe de 82 à 76 px et la face est un peu plus grande), rien n'est décalé dans la face).

## 1.66 — 2026-12-07
- Kenwood TS-890S, liaison réseau : même face et mêmes commandes, plus la liaison réseau du poste (KNS, TCP 60000). Nouvelle liaison « LAN Kenwood KNS (CAT + waterfall + son) » : tout le CAT passe par le réseau (connexion ##CN / ##ID, maintien de la liaison, reconnexion automatique) ; ou, avec la case « CAT sur un port COM » de la fenêtre « Réglages LAN » (port, débit, RTS, DTR s'y règlent), le CAT reste sur ce port COM et le réseau ne porte que le waterfall et le son, les deux liaisons en même temps. Touche WATERFALL : spectre et waterfall du poste dans une fenêtre (bandscope ##DD2, 640 points, CENTER / FIXED / SCROLL), mêmes réglages que les waterfalls des autres postes. Fenêtre « Réglages LAN » (bouton sous la liste Liaison, clic droit sur Liaison ; s'ouvre seule à la première connexion) : adresse IP, compte KNS (mot de passe protégé pour votre session Windows), son du poste dans les haut-parleurs du PC et micro du PC vers le poste pendant l'émission (VoIP du poste, RTP 16 kHz) ; son et micro sont à cocher, rien n'est activé tant que vous ne le demandez pas. Jamais essayé sur un vrai poste : l'émission du micro (format des échantillons) est à essayer d'abord sur charge fictive.
  Fichiers : Ts890Lan.cs (liaison, son, lien avec le poste), Ts890Dlg.cs (compte), Ts890Test.cs (essais contre un faux poste : série « kns »). Source : manuel « PC Control Command Reference » du TS-890S (##CN, ##ID, DD0, ##DD2, BS3, BS4, BSM, ##VP).

## 1.65 — 2026-12-07
- FTdx5000 F9PK repris d'après le manuel d'utilisation : face avant reprise point par point d'après le manuel : boutons centraux à deux commandes qui lisent enfin la valeur du poste (ils restaient à zéro) ; sélecteur METER cliquable (clic = fonction suivante, clic droit = précédente, molette) et le S-mètre suit ; molette sur les boutons ANT / ATT / IPO / R.FLT / AGC / NB (le clic garde son rôle) ; clic droit sur DIM = menu des 4 luminosités 0 à 15 (menus 008 à 011) ; CLASS-A pleine largeur, C.S dessous, avertissement du manuel avant activation et bouton rouge quand elle est active ; voyants RX / TX exclusifs ; un clic dans la zone d'un récepteur (afficheur, groupe de fonctions, boutons VFO-A / VFO-B, curseurs MAIN / SUB) le sélectionne ; TUNE maintenu 0,5 s = accord, SPLIT maintenu 2 s = Quick Split (menu 037), A▶M / M▶A = copie seulement après 2 s, CLAR/GRP et BAND/MCH : appui bref / 1 s ; fenêtre Menu du FTdx5000 : colonne Signification remplie avec la fonction de chacun des 176 menus (manuel d'opération français); PROC = arrêt / PROC / MIC EQ à chaque appui ; TXW actif tant qu'il est maintenu ; ENT maintenu 2 s = commande du rotor (RO) ; Quick Split avec le même mode ; clic droit CLASS-A = BIAS (menu 169), clic droit SPLIT = écart Quick Split (menu 037) ; indicateurs de l'afficheur VFD allumés enfin visibles (texte noir sur noir). Contrôle de toutes les commandes envoyées par la face F9PK (clics réels en poste virtuel, journal CAT relu, comparé au manuel CAT) : Quick Split = commande QS du poste (au lieu d'une émulation), niveau BIAS = CA1 + 3 chiffres, RESET de WIDTH = SH P2 00 (largeur par défaut du mode).
  FTdx5000 : bouton MIC EQ sous PROC (PR2 / PR1 : PROC n'active plus que le processeur), clic droit = fenêtre « Microphone Equalizer » avec courbes (menus 151 à 168, non essayée sur vrai poste) ; bloc VFO B / SPLIT / QSX, règle et boutons down…up retirés (zone libre en bas à droite).
  FT-2000 (validé sur le vrai poste) : touche PROC = cycle de la touche du poste (PR0 rien, PR2 MIC EQ seul, PR1 MIC EQ + PROC), « MIC EQ » en petit sous PROC, clic droit = fenêtre de l'égaliseur (menus 125 à 142, TX BPF EX085), option FT8/FT4 « MIC EQ désactivé ».
  Ajouts : FTdx5000 F9PK, zone libre en bas à droite remplie de 11 touches reprises du FT-2000 (TUNE audio, ROS / mesures, FT8/FT4, EXT-GND PA = menu 172, TX BPF, NOTCH LARG., VOIX 1-5 + STOP, KY 1-5, MÉMOIRES, DÉCALAGE FM, CTCSS) ; clic droit DÉCALAGE FM = valeur du décalage relais (menus 081 / 082), clic droit CTCSS = 50 tonalités normalisées (CN), valeurs affichées sur les touches (si décalage et si CTCSS actif) ; touche « Lock potentiomètres verticaux » (verrouille les 25 curseurs du bas, non mémorisée) ; correctifs : les curseurs verticaux ne ratent plus un réglage fait pendant la lecture initiale du poste, la fin de cette lecture n'attend plus les commandes lues toutes les 6 s ; FTdx5000 : afficheurs OLED II / III, les modes AM-N et FM-N (codes D et E) sont reconnus comme largeur fixe. Le FTdx5000 standard garde sa face inchangée.
  Les leviers essayés puis refusés (ANT 1-4, ATT, IPO, R.FLT, AGC) sont revenus au clic = valeur suivante, avec la molette en plus.

## 1.64 — 2026-12-06
- NOUVEAU POSTE « Yaesu FTdx5000 F9PK » (Ftdx5000F9pk.cs, F9pkWidgets.cs) : mêmes commandes que le FTdx5000, face avant à l'ancienne (S-mètre et afficheur en haut, touches de bande / mode / NB / SPOT / KEYER / BK-IN / DOWN / UP à droite, boutons à deux commandes concentriques, mélangeur de 25 curseurs en bas ; réécrit point par point : afficheur VFD des deux récepteurs, clavier ENT de saisie de fréquence, touches de mode, RX CLAR / CLEAR / TX CLAR, VFO B / SPLIT / QSX, VRF / µ-T par la commande VF ; C.S et CLAR/GRP mémorisés localement sans commande CAT). Boutons à deux commandes (HKnob2) : centre = commande intérieure, anneau = commande extérieure (MON / PROC, SQL / NB A et B, MIC / RF PWR, SPEED / PITCH, VOX / DELAY, AF / RF A et B, SHIFT / WIDTH A et B). Curseurs (HSlide) = doubles des mêmes commandes. Dessin refait à neuf (pas de copie d'image). Afficheurs OLED II / III en version étroite. Le reste des commandes reste dans « Ajouter » (vue config).
- FTdx5000 : fenêtre Menu avec les 176 noms et valeurs possibles du manuel CAT (MenuX5.cs, extraits du PDF en mode brut) ; afficheur I (VFO-B) relu par OI (suit le canal quand le VFO-B est en mémoire) ; afficheurs OLED II / III : réglages relus toutes les 0,9 s.

## 1.63 — 2026-12-06
- Correctif 1.62 : vues en chiffres des afficheurs OLED II / III du FTdx5000 : les polices partagées étaient libérées (using), d'où une croix rouge sur ces afficheurs et sur d'autres éléments après un clic. Actions de capture dspa / dspb.

## 1.62 — 2026-12-06
- FTdx5000 : clic gauche sur les afficheurs OLED II (VFO-A) et III (VFO-B) = vue suivante (courbe du passe-bande, SHIFT / WIDTH, CONT ou APF / NOTCH / DNF) ; documentation LISEZMOI / AIDE / HELP. Après MCH ▲/▼, V/M, M→V, V→M : fréquences A / B et modes relus tout de suite (Rig.reread). Limite : les commandes de mémoire CAT du FTdx5000 ne concernent que le VFO-A ; afficheur I en rappel de mémoire sur le VFO-B non confirmé (journal du moniteur CAT à demander).

## 1.61 — 2026-12-06
- Nouveau SERVEUR TCI (TciHost.cs, Paramètres du bouton Serveur > onglet TCI) : HamRadioLink se présente comme ExpertSDR / Thetis (WebSocket, port 41002 par défaut, ce PC seulement sauf coche réseau local) et pilote le poste du premier serveur : fréquence VFO A / B, mode, split, émission (trx), S-mètre (rx_smeter / rx_sensors) ; autres commandes retenues et renvoyées ; puissance (drive = bouton PWR, % de l'échelle), volume (AF, -60 à 0 dB), son de réception (carte son du poste, clic droit sur AF ; audio_start, int16/24/32/float32, 1-2 voies, 8-48 kHz) et son d'émission (trx:0,true,tci : le serveur cadence le client, son rééchantillonné à 16 kHz et joué sur la carte son d'émission MicRoute) : une case chacun (tci.power / tci.volume / tci.rx / tci.tx, défauts non / non / oui / non) ; pas d'IQ. Essayé avec un client WebSocket (poste virtuel Rocket : fréquence, mode, émission, S-mètre ; FT-2000 virtuel : drive et volume) ; le son RÉEL (réception et émission) n'est pas essayé faute de carte son de poste.
- Fenêtre Serveur de commande : cinq boutons d'onglets (Commande IP, HRD DDE, Android / Web, Nom DDNS, TCI) au lieu d'une seule longue page ; capture par --srvshot=préfixe.
- Rocket, poste virtuel de démonstration : le bouton AF restait coincé à 100 % (la valeur était remise à la valeur enregistrée tant qu'aucune carte son n'était choisie : RxAudio.Local accepte maintenant le Rocket sans carte) ; le S-mètre et la puissance bougent (YaesuSim, Program.DemoSim, jamais pendant les essais). Essais : 12 séries vertes.

## 1.60 — 2026-12-06
- Retour de F5RCT sur le vrai Rocket (fréquence, mode, PTT, split, CLAR, A/B, S-mètre, puissance, échelle Po : tout fonctionne). Corrections : bouton CLAR Hz trop sensible (le glisser / la molette passent au cran de 10 Hz comme CLAR du FTdx10, HKnob.Fine inclut clarf) ; valeur du décalage CLAR plus grande (clarf police 220 %, HKnob.Draw suit FontPct) et affichée 0 d'office ; CLAR 0 remet aussi le décalage affiché à zéro (Rig.SetRadio) ; liaison par défaut du Rocket 38400 bauds, 8N1 (1 bit d'arrêt) ; nouveau bouton AF (volume de l'écoute du poste sur le PC : entrée MICRO / carte son de Windows, clic droit > carte son ; RxAudio.PcOnly, rien envoyé au poste) ; démarrage : attente de 1,5 s après l'ouverture du port et octets parasites ignorés (Y5Link.Settle) pour la fausse émission d'une seconde et les chiffres 10, 100… vus au démarrage (cause supposée : poste qui redémarre à l'ouverture du port ; NON VÉRIFIÉ sur le vrai poste). Réglages CW 5E/60/62 : non nécessaires (configuration). Essais : 12 séries vertes.

## 1.59 — 2026-12-06
- Paire com0com (Com0Com.cs) : création et suppression passent par cmd /c "cd /d <dossier de setupc> && setupc ..." (un cmd élevé ignore WorkingDirectory et démarre dans System32 : « SetupOpenInfFile(com0com.inf) ERROR: 2 »). Signalé par un utilisateur, corrigé ; CONFIRMÉ FONCTIONNEL par l'utilisateur sur une vraie création (2026-12-06).
- Fenêtre « Créer une paire » (PairDlg) : deux menus déroulants de numéros COM libres 1 à 60 (Com0Com.FreeList) ; défaut = deux numéros consécutifs ≤ COM20 en partant de COM19 (Com0Com.FreeNumbers), OmniRig ne se connectant que jusqu'à COM20.
- Essais : voir REPRISE.md.

## 1.58 — 2026-12-06
- Nouveau poste « Rocket » (F5RCT, HF LSB/USB/CW, base FT-817) : clé `rocket`, Rocket.cs (face par défaut d'après l'export de son constructeur : cases de bande et de mode séparées, voyant CONNECTÉ, éléments FT-817 absents retirés de la face, commandes gardées dans « Ajouter »), Y5Models (YaesuBin.cs), puissance max 10 W (MeterCal.DefPMax), modes limités à LSB/USB/CW. Ctl.DFontPct / DColOn : taille de police et couleur par défaut propres à un élément (Réinit les respecte). Non repris : réglages CW 5E / 60 / 62 (EEPROM).
## 1.57 — 2026-12-05
- Vue config, « Ajouter » (AddDialog) : étapes fonction → nom → type ; types limités à ceux cohérents avec la commande (AddDialog.Allowed) ; sans fonction choisie, le type filtre la liste ; code CAT caché (case avancé) ; l'élément suit la souris, clic = pose, Échap = annule (MainForm.StartPlace / PlaceFilter) ; section d'accueil entourée.
- Nouveaux types : fenêtre VFO (HFreq, Ctl.Share = VFO d'origine) ; grand S-mètre à aiguille (création, double Fn "big", SUB Fn "sub", fonctions du clic gauche Ctl.Fns) ; vu-mètre avec fonction (MeterFn : S, PO, ROS, ALC, COMP, ID, VDD → MeterCal.Scale par Fn) en barres ou aiguille (Ctl.Look) ; 14 voyants intelligents (LedCond : conditions, seuil Thr, Blink, couleur).
- Rangées éclatées d'office à l'entrée en vue config (RowSplit, MainForm.AutoSplitAll) : cases à part, Ctl.Share = rangée d'origine (Rig.Set redirige, lecture par la rangée, pas de lecture propre) ; sortie sans changement = défait sans question ; Ctl.Removed (éléments d'origine retirés) enregistré dans le fichier cat.
- Sélection : clic + Suppr (confirmation), groupe par tracé (GroupFilter, menu), tirer le groupe, zone qui emporte son contenu (Alt = seule), Ctrl+A/C/X/V/Z/Y, flèches, plans Ctl.Z (Ctrl+PageHaut/Bas, enregistré dans layout), redimensionnement par tous les bords (vu-mètre : proportions), Aligner par zone + référence (Align.Run(d, zone, ref)), Retour avant ; historique étendu aux réglages du clic droit et à Réinit (Snap + CatPart / ApplyCat).
- Clic droit : taille des inscriptions (Ctl.FontPct) et couleurs actif / non actif (ColOn / ColOff) pour tous les éléments ; bandeau de la vue config : la ligne du haut reste, les cases de postes sont masquées.
- Clavier de fréquence à l'écran (FreqPad) : clic dans la fenêtre d'un VFO hors des chiffres ou double clic ; taille A− / A+ (Cfg keypad.pct 60-300).
- Essais : 12 séries vertes (acom : un échec de chronométrage sous charge, vert à la relance) ; nouveaux contrôles : types cohérents (tous postes), éclatement des rangées (tous postes), voyants, zone + référence, fonction / couleurs / voyant relus.
## 1.56 — 2026-12-05
- FTdx101, potentiomètre VC-TUNE (vctf / vctf2) : en le mettant au minimum il indiquait le maximum puis revenait au minimum, réactions parfois incohérentes. Cause : les positions intermédiaires lues pendant l'envoi des pas relatifs s'affichaient, et chaque mouvement relançait une nouvelle chaîne d'envois qui chevauchait la précédente. Corrigé dans Rig.cs (VctGo / VctStep) : l'affichage garde la cible pendant le réglage (hold 900 ms renouvelé à chaque pas, 300 ms après la fin), et un réglage en cours voit seulement sa cible changer (une seule chaîne). Non vu sur le vrai poste ; si le défaut persiste : lignes « VC-TUNE » / « VT » du journal CAT (le poste « boucle »-t-il en bout de course ?).
- Essais : 12 séries vertes (acom : 3 échecs de chronométrage une fois sous charge, verts aux 2 relances).

## 1.55 — 2026-12-04
- Avertissement « Serveur de commande impossible » encore vu chez un utilisateur (1.53 → 1.54, PC récent) malgré les 15 s de nouvelles tentatives : la cause n'est donc pas seulement l'ancienne instance. Le message indique maintenant QUI occupe le port (netstat -ano → PID → nom du programme ; « une autre instance de HamRadioLink est encore ouverte » le cas échéant) : MainForm.PortOwners. Hypothèses restantes : deux instances ouvertes, serveur 1 et serveur 2 réglés sur le même port, autre logiciel sur 7809 / 7810. Non reproduit.

## 1.54 — 2026-12-04
- Clic droit sur la liste du port COM (en-tête principal et fenêtre de gestion de l'ampli) : menu « Actualiser la liste des ports COM » (MainForm.RefreshPorts, AcomManagerForm.Ports). Non vu à l'écran.

- Info (aucun code) : « CAT ERROR » de l'ampli ACOM = défaut 112 (niveau 1) levé par l'ampli quand SA liaison CAT avec le poste ne répond pas (menu CAT/AUX SETTINGS de l'ampli : OFF si pas de câble CAT, sinon bon jeu de commandes + vitesse + RS-232/TTL). Le protocole série ACOM décodé n'a aucune commande pour l'effacer ni pour régler ce menu : impossible depuis HamRadioLink.
- Essais : 12 séries vertes.

## 1.53 — 2026-12-04
- Mise à jour automatique : « Serveur de commande impossible : une seule utilisation de chaque adresse de socket… » apparaissait chez certains utilisateurs au redémarrage (l'ancienne instance libère encore le port). MainForm.CmdServersUp : nouvelle tentative chaque seconde pendant 15 s, l'avertissement n'apparaît qu'après. Non reproduit : correction par raisonnement. Essais : 12 séries vertes.

## 1.52 — 2026-12-04
- VC-TUNE (suite) : course mesurée par l'utilisateur sur le poste : 8 (tout à gauche), 84 (milieu), 169 (tout à droite) ; le potentiomètre affiche −81 / 0 / +81 (échelle linéaire de chaque côté du milieu : Rig.VctShow / VctReal), la vraie valeur du poste reste 8-169.
- FTdx101, bouton PROC : la face reprenait les valeurs du FTdx10 (allumé = PR01, éteint = PR00) ; le manuel CAT du FTdx101 dit PR P1 = 0, P2 : 1 = OFF, 2 = ON → allumé PR02;, éteint PR01; (YFace_ftdx101). Non confirmé sur le poste.
- Ampli ACOM, suivi de bande, tous modèles : la correction pas à pas se base sur la plage renvoyée par l'ampli (indépendante de la numérotation du modèle) ; si la fréquence du poste n'est dans aucune bande de l'ampli (ex. 60 m sur un modèle sans cette bande), le sens de correction s'inverse et la correction s'arrête (journal « ampli »). Les plages propres à chaque modèle (600S, 700S, 1200S, 1400S, 2020S) n'ont pas été vérifiées une à une ; seul le 500S est confirmé.
- Essais : 12 séries vertes (mêmes totaux que la 1.51) ; FTdx101 : seuls les 2 échecs anciens « scopem ».

## 1.51 — 2026-12-04
- Ampli ACOM, suivi de bande : le 500S a 12 bandes (160 80 60 40 30 20 17 15 12 10 6 4, manuel §8.1) ; la table à 10 bandes décalait le numéro au-dessus de 60 m. Maintenant : 1er essai par numéro (table à 12), puis correction pas à pas (bande suivante/précédente) d'après la plage Low1-High1 renvoyée par l'ampli, journal « ampli ». Fichier src\Acom\AmpGuard.cs (Follow). Non confirmé sur le vrai ampli.
- FTdx101 VC-TUNE : le potentiomètre (vctf / vctf2) affiche maintenant la position 0-255 lue sur le poste (VT P5, relue toutes les 6 s) ; le déplacer envoie des pas relatifs VT P1 1 signe n (n 0-9) et relit la position jusqu'à la cible (±1, 40 envois max, taille réelle d'un pas mesurée) : Rig.VctGo / VctStep. NON CONFIRMÉ sur le vrai poste (sens de P3/P4 supposé relatif ; journal CAT « VC-TUNE : position … pour la cible … »).
- Ampli ACOM, PTT : le protocole série ACOM ne comporte AUCUNE commande d'émission ; l'ampli passe en TX par l'entrée KEY IN (câble TX GND du poste, voir « ACOM CAT cables … » p. 18-26, FTX-1 = câble du FTDX10, broche 13 KEY-IN / 2 TX GND). Rien à coder.

## 1.50 — 2026-12-04

- **FTdx101, VC-TUNE** (`YFace_ya2.cs`, `CatalogsY2.cs`) : touche `vct` / `vct2` (VT P1 P2 +0 ; lecture `VT0;` → `VT P1 P2 P5P5P5 P6`, P6 = 0 / 1 / 2) et potentiomètre `vctf` / `vctf2` (−9 à +9, écriture `VT01{v:+1};`, aucune lecture : le décalage n'est pas renvoyé ; P5 = position 0 à 255 de la barre graphique, non reprise). Rangés dans `Y2RxCol` à droite d'APF. Catalogue : `VT|VCT (VC TUNE)|VTP1P2-/+P4;|VTP1;`.
- **Choix du VFO** : `HFreq.Down` (clic = `VS` seul, sans changer de chiffre), cadre jaune du VFO actif (`g90`, `ftdx101`, `ftx1`), `HDial.Bump` agit sur `fb` quand `vs` = 1 (FTdx101 / FTX-1). `Rig.Set` : un changement de `vs` envoie aussi `txsel` (FT 2 = MAIN / 3 = SUB) quand le poste le possède (FTdx101) : l'émission suit le VFO choisi.
- **Cadre « VFO »** : « ACCORD » / « MOLETTE PRINCIPALE » renommés sur tous les postes (`IcomFam`, `IcomOld`, `Kenwood`, `KwFace_kw*`, `Radios`, `Tci`, `YFace_ya1` / `ya2`, `YaesuBin`, `YaesuLeg`, `IFace`) ; les « ACCORD ATU » du tuner sont inchangés.
- **Width** (`MeterCal.cs`, `Widgets.cs`, `Options.cs`) : champ `Ctl.Mid` (bouton à point milieu : tracé en deux parties, double clic = retour au milieu ; FTdx101 `width` / `width2` : `Mid` = 15, table de largeurs du FTdx101 en SSB). `MeterCal.ModeKind` / `KindOf` : famille du mode (« cw » si le libellé commence par CW, « am » pour AM / FM / NFM / WFM / DATA-FM…, sinon « ssb »). Étalonnage `widthcw` (clé `cal.<poste>.widthcw`) en plus de `width` ; sans étalonnage CW : bornes du bouton → 25 Hz / milieu → 300 Hz / maximum → 2000 Hz ; un étalonnage CW n'est pas borné. `KnobText` renvoie « » en AM / FM pour WIDTH et SHIFT. `KnobCalDlg` : titres « Width (Largeur de filtre) SSB / CW », pas CW 25 à 2000 Hz. `Options.KnobScalePage` : boucle `width`, `widthcw`, `contf`, `rfpwr`.
- **Simulateur** (`CatSim.cs`) : réponse à `RF` jamais 0 (sinon le poste restait bloqué 15 s) ; réponse à `VT P1;` au format réel (état mémorisé, position 128, plage 1). `Rig.CheckLoaded` journalise les commandes restées sans réponse.
- Essais : 12 séries (`tests.sh` : kw 77201, y5 5876, leg 13455, civ 221109, tci 1837, menu 20, pick 987, ptt 6, srv 60, maj 2265, dead 4, acom 51) ; au test complet du FTdx101, 2 échecs « scopem » (clic droit sur le choix du scope) déjà présents en 1.49, et 3 échecs FTX-1 (md1 / md0 se chevauchent, verrou) identiques en 1.49. **MainForm.cs** : version 1.50, action d'essai `vfodial` (`--shot=x.png,16000,vfodial`).

## 1.49 — 2026-12-03

- **Un ampli par poste** : `AcomCfg.Prof` / `ProfName` / `Scope(prof, nom, action)` (clés `amp.<poste>.<nom>` pour type, port, démarrage, mise sous tension, sécurité ; présentation, couleurs, crête et premier plan restent communs), `Migrate(poste)` (reprise unique de l'ancien réglage `amp.*` pour le poste actif, drapeau `amp.migrated`). `AcomHub` : une liaison et un panneau par poste (`LinkOf`, `Link` / `Panel` = poste courant, `EachPanel`, `ConnectAtStart(…, postes)`, `Shutdown` ferme tout). `AmpGuard.Tick` : chaque poste est comparé à SON ampli (`TickRig`), alarme avec tonalités passées en paramètres. `AcomForm` : modèle et titre propres à la fenêtre (`Mod`, `Title()`). `AcomManagerForm` : `Prof` / `ProfName`, enregistrement dans la portée de son poste. `MainForm` : `UpdateAmpBtn`, `Activate` met `AcomCfg.Prof` à jour, `ManageAmp` recrée la gestion si le poste actif a changé. Même ampli (même port) sur deux postes : `AcomHub.TakeOver(poste, port)` (appelé à l'enregistrement de la gestion) met « Aucun » sur les autres postes concernés, ferme leur liaison et leur panneau, ajoute une alerte (`AlertLog`, `CatLog`, `RosGuard.Notice`) ; `ConfiguredElsewhere` prévient dans la gestion avant validation ; `AcomLink.Busy` / `UsedElsewhere` refusent une 2e connexion au même port (secours). `AcomHub.Rigs` = postes ouverts. Suivi de bande : `AcomCfg.FollowBand` (`amp.<poste>.follow`, coche de la gestion), `AmpGuard.Follow` / `BandId(hz)` (1 à 10 : 160, 80, 40 et 60 = 3, 30, 20, 17, 15, 12, 10, 6) : commande de bande `AcomLink.SetBand` envoyée quand la bande du poste diffère de celle de l'ampli, hors émission (poste ou ampli), après 800 ms, au plus toutes les 3 s.
- **src/Acom/AmpGuard.cs** (nouveau) : sécurité de puissance de l'ampli. `Level(fwd, pmax, soft, hard)` (0 rien, 1 baisse, 2 moitié), `Half`, `StepUnits` (pas = 1 unité de RF power ; 1 W quand le réglage est en watts). Minuterie 150 ms sur les postes en émission ; Pmax FT8/FT4 si `PmaxGuard.Ft8On` ; deux mesures de suite ; baisse de 1 toutes les 600 ms entre Pmax + 10 et Pmax + 50 ; à Pmax + 50 puissance / 2, alarme `Alarm(sec)` (tonalité 1 puis 2, 250 ms chacune, en boucle, 15 s minimum), `Test()` 3 s ; messages dans `AlertLog` et `CatLog`, jamais de son entre les deux seuils ; puissance laissée réduite. `PmaxGuard.Ft8On` rendu public.
- **AcomForm.cs (AcomCfg)** : réglages `amp.guard`, `amp.pmax`, `amp.pmaxft8`, `amp.guard.soft` (10), `amp.guard.hard` (50), `amp.guard.alarm`, `amp.guard.f1` (1000), `amp.guard.f2` (2000), `amp.guard.sec` (15) ; Pmax par défaut = celui du modèle. **AcomManager.cs** : bloc « Sécurité de puissance » (coche, 2 Pmax, 2 marges, coche alarme, durée, tonalités + bouton Test alarme sur la même ligne), changement de modèle remet les Pmax par défaut s'ils n'étaient pas modifiés.
- **AcomModels.cs** (nouveau) : tableau des 6 modèles (échelles directe / réfléchie, zones rouges, graduations, Pmax, Pmax FT8 = 20 %, drapeau `Rcu`, touches de bande) relevées dans le logiciel du constructeur ; `AcomModel.For` = le modèle choisi dans la gestion des amplis fait foi ; le modèle annoncé par l'ampli n'est que relevé dans le journal des commandes (texte corrigé en 2.23, il disait l'inverse). **AcomLink.cs** : `SetBand`, `TypeKey`, ampli simulé du modèle choisi. **AcomForm.cs** : échelles par modèle, présentation `Rcu` (1400S, 2020S : fréquence en MHz, `BandKeys` 10 touches `bk<n>`, décalage `dy` de 40, taille de fenêtre selon le modèle).
- **AcomTest.cs** : 51 vérifications (suivi de bande, reprise de l'ampli par un autre poste, réglages et liaisons par poste, seuils, moitié, pas, tableau des modèles). **MainForm.cs** : version 1.49, variable `HRL_AMP` pour les captures. Sources des échelles et des figures : manuels du constructeur (1200S, 2020S, 1400S) lus en PDF ; télémétrie confirmée par un projet public de commande des ACOM.

## 1.48 — 2026-12-03

- **Radios.cs** : `BigForce(key)` / `AddBigForce` : S-mètre à aiguille (`Kind.Gauge` « bigmeter », `HBigMeter`) sur tous les postes sauf ft2000 / ftdx10 / ftx1 / g90 / ft991a-df5dp, placé à droite du plus large afficheur de fréquence (jamais en bas), barres `sm` derrière ; inerte avec un message si le poste n'a pas de lecture S. `Harmonize` appelle aussi `Ftdx9000Fix`, `Ts10Fix`, `Ic706Fix`.
- **SMeterImg.cs, MainForm.cs (ApplyBigMeter), Widgets.cs, FaceTidy.cs** : 2e aiguille « bigmeter2 » (S du récepteur secondaire en réception, ALC en émission : FTdx9000) ; plusieurs aiguilles par face.
- **Df5dpLook.cs** : `Look.Enabled` vrai par défaut (boutons acier brossé pour tous).
- **KwFace_kw4.cs** : face du Elecraft K2 refaite (16 touches SW nn, SW36 / 37 / 80 / 81, menu direct). **IcomOld.cs** : IC-78 (aiguille à côté de la fréquence), mémoires (nombre de canaux), P1 / P2 / CALL, IC-910H (VOX gain / anti / délai 1A 02-04, reprise du scan 0E, annonces 13 00-02). **IFace_ia4.cs** : IC-756 / PRO / PRO II / PRO III. **Fix9000.cs** (nouveau) : FTdx9000 (RM 06-11, ML0 3 chiffres, KP 0-15, NL 0-255, SH 0-31, IS ±1000). **Fix10.cs** (nouveau) : TS-790 (XT retiré, libellé ALT). **Fix706.cs** (nouveau) : IC-706 / IC-706MkII (commandes absentes retirées, cadres vides supprimés).
- **src/Acom/** (nouveau) : `AcomProto.cs` (trames 0x55 + type + longueur + contenu + somme, messages 0x11 / 0x27 / 0x2F, commandes 0x81 / 0x86 / 0x91 / 0x92, 144 défauts), `AcomLink.cs` (liaison série 9600 8N1 sans flux, ouverture / fermeture / écritures en arrière-plan, acquittement de chaque message, interrogation de secours, délai de réponse 5 s, mise sous tension DTR + RTS 3 s, ampli simulé `AcomSimPort`), `AcomForm.cs` (panneau 3 présentations, `AcomColors` 18 couleurs, fenêtre INFO), `AcomManager.cs` (gestion des amplis, `AcomHub`), `AcomTest.cs` (essais `HRL_ONLY=acom`, 41 vérifications). Réglages `amp.*` (settings.ini). Aucune boîte de dialogue modale.
- **MainForm.cs** : touche « Ampli » (1552, 50) ; `FitCivRow` resserre la rangée port / CI-V ; actions d'essai `amp0…`, `ampoff`, `ampinfo`, `ampmgr`, `optcol`, `ampcol`, `g90dial`, `comview`. **Options.cs** : section « Ampli ACOM » (18 couleurs, page défilante) dans « Couleurs de l'interface ».
- **Widgets.cs** : `HDial.Bump` : sur le G90 avec le VFO B actif la molette écrit le VFO sélectionné ; `HFreq` : VFO B cerclé de jaune. `HRow` : grille maître (`Tail`, `Tail2`, `TailOf` dans `Ctl`) : 15 modes + FT8/FT4 en cases identiques, MODE SUB sur 2 × 2, 1 pixel réservé au bord ; `HBtn` : tracé identique aux cases de la grille quand `TailOf`. **FaceTidy.cs** (`Ftx1Fix`) : zone Mode du FTX-1 en une seule grille. **Ftx1ModeTest.cs** (nouveau, sous-ensemble `y5`) : mesure des pixels dessinés à 15 échelles.
- **journal/LogbookForm.cs, JApp.cs** : la sélection des contacts exportés reste (`ReloadKeep`).
- Version 1.48 (`MainForm.Version`). Sous-ensembles d'essai : kw, y5, leg, civ, tci, menu, pick, ptt, srv, maj, dead, acom (tous verts).
## 1.47 — 2026-12-02

- **NoIp.cs (dossier src)** (nouveau) : client DDNS (No-IP, Dynu, FreeDNS, DuckDNS, ChangeIP, DynDNS ; réglages noip.on / svc / host / user / pw / ip / last) ; lecture de l'adresse publique toutes les 5 min, mise à jour si elle change ou tous les 7 jours, arrêt sur « identifiants refusés » ; démarré par `MainForm.StartServer`. Bloc DDNS dans `ServerDlg.cs` ; adresse IP du PC à côté de « Activer le serveur de commande ».
- **RemoteSrv.cs** : ordre tactile 5 = appui long (flèche d'un `HDial` : WM_LBUTTONDOWN maintenu jusqu'au relâchement ; ailleurs clic droit) ; `touch5=1` annoncé dans le message d'information ; `HDial.OnArrow` (Widgets.cs).
- **MemList.cs, MemYaesu.cs, MemIcom.cs, MemKenwood.cs** : touche MÉMOIRES (Charger, Modifier, Nouvelle, Supprimer, Enregistrer / Restaurer une configuration), essai hors poste `--memtest=fichier.txt`.
- **MicEq.cs** : préréglages de l'égaliseur d'émission. **FTX-1** : corrections de face.
- **MemList.cs** : bouton Supprimer (Icom `1A 00 … FF`, TS-890 `MA5`, autres Kenwood fréquence 0, Yaesu écriture à fréquence 0 puis relecture).
- **RxAudio.cs / RigMonitor.cs** : ampli BF de l'écoute sur le PC, 0 à +20 dB par 5 dB (clic droit sur le volume), limiteur doux, réglage `rx.<poste>.amp`.
- **IcScopeUi.cs, IcScope.cs** : waterfall à la manière de l'IC-7760 pour tous les postes à spectre (dB, heure UTC, bande passante d'émission, survol, touches `wf_*`), `ScopeData.RowT` / `Paused`.
- **G90Fix.cs** (nouveau) : face du Xiegu G90 (colonne d'alimentation, vumètres à barres S / Po / Swr, FIL, VFO A / VFO B fixes avec clic et mode mémorisé par VFO, modes DATA-U / DATA-L / WFM par `Ctl.Spans`, TUNE sous PAS, bande passante d'émission selon FIL et le mode, « Tone CW », « CW WPM »). Commandes non confirmées sur poste : `25 01`, `26 00`, FIL (`06` / `04`), WFM.
- Aucun essai sur poste réel, ni DDNS réel, ni 4G réelle.

## 1.46 — 2026-12-02

- **Faces avant (tous les postes sauf ft2000, ftdx10, ft991a-df5dp)** : refaites d'après les manuels. Dispatchers par famille : `KwFace.cs` + `KwFace_kw1..kw5.cs` (Kenwood / Elecraft), `YFace.cs` + `YFace_ya1.cs`, `YFace_ya1t.cs`, `YFace_ya2.cs`, `YaesuFace2.cs` (Yaesu récents), `FaceKit.cs` + `YLegFace.cs` (Yaesu anciens), `IcomOld.cs`, `IFace.cs`, `IFace_ia2.cs`, `IFace3.cs`, `IFace_ia3.cs`, `IFace_ia4.cs` (Icom / Xiegu) ; catalogues de commandes `CatalogsKw2.cs`, `CatalogsY2.cs`, `CatalogsY5.cs`, `CatalogsYb2.cs`, `CivCatalogs2.cs`, `CivCatalogs3.cs` ; toutes les commandes du catalogue sont proposées dans « Ajouter » (vue config).
- **FaceTidy.cs** (appelé à la fin de `Radios.Harmonize`, `HRL_NOTIDY=1` le désactive) : cadres de premier niveau re-découpés en rectangle plein (arbre de coupes libres, deux ordres essayés, score de déformation), zoomés sur tout l'espace utile (1860 x 972), cadres vides retirés, contenu justifié (bandes puis colonnes, écarts <= 18 px, potentiomètres et molette jusqu'à 1,8 fois) ; `HRow` (Widgets.cs) étire la dernière rangée de touches ; `Ftx1Fix` (FTX-1 : alignements Mesure ROS / METER / MENU / TUNE).
- **Menus** : `MenuY_ya1.cs`, `MenuY_ya2.cs` (FT-891, FT-710, FT-450D, FTdx101, FTdx1200, FTX-1), `MenuKw.cs`, `MenuKw890.cs`, `MenuKw990.cs`, `MenuKw2.cs`, `MenuKwEl.cs`, `MenuKwEl2.cs` (Kenwood / Elecraft), `IcomMenu.cs` (1A 05 des Icom) ; export / import TXT ; `MicEq.cs` généralisé.
- **IcScope.cs / IcScopeUi.cs** (nouveaux) : spectre et waterfall des Icom par CI-V 27 00 (`ScopeData.Feed` assemble les trames, `Keep` active 27 10 / 27 11 et alerte 115200 bauds, `CivLink.ScopeFeed` détourne les trames), `Kind.Scope` + `HScope` (élément de face), `ScopeCtl` (clic = accord, clic soutenu = niveau du bruit, molette = SPAN ou zoom d'affichage, clic droit = commandes du scope + réglages d'affichage), `ScopeUi` (réglages par poste `wf.<poste>.*`), `ScopeForm` (fenêtre détachée), `AddIcScope` (cadre pleine largeur sous l'afficheur).
- **IqSpectrum.cs** (nouveau) : spectre I/Q des Xiegu G90 (±24 kHz), X6100 (±48 kHz) et X6200 (essai, 48 à 384 kHz) : capture WASAPI stéréo (I gauche, Q droite), FFT 4096 à recouvrement 50 %, centre = fréquence du poste ; réglages `iq.<poste>.carte / miroir / gain / span` ; essai `IqSpectrum.SelfTest`.
- **XgFace.cs** (nouveau) + `Civ.cs` : X6200 d'après le tableau CI-V V1.0.6 : mode / DATA / filtre par 26 00 (jetons `26@M`, `26@D`, `26@F`, `26@UD` de CivLink et CivSim), VFO A / B (07 00 / 07 01), A = B (`07@A2B`), FT8/FT4, largeur du filtre (1A 03, format `xgw`).
- **IC-7760** (`MainForm.cs` : `UpdateIc`, `Relayout`) : la fenêtre de l'IC-7760 est placée dans la zone de la face sous le bandeau commun (plus de barre propre) ; `ic7760\MainForm.cs` : mise à l'échelle horizontale et verticale séparées, `IsConnected`, `SetLink`, `ConnectToggle`, `ShowMon`, `ShowCfg` ; `ic7760\Ui.cs` : look acier (Paramètres > Look des boutons) ; vue scindée : message à la place de la fausse face ; `Restore` ne remet plus la taille d'origine d'une fenêtre agrandie.
- **Journal** : `journal\MetalFrame.cs` (fenêtre sans bordure Windows, cadre gris métal de 3 px, barre de titre dessinée, déplacement et redimensionnement), liseré argenté sous la liste, séparateur déplaçable entre trafic du cluster et bargraphes (`cl.mw`).
- **Divers** : `BtLink.cs` bouton « ARRÊTER L'ALERTE SONORE » ; `RosSweep.cs` plage libre (10 à 1 000 000 kHz, pas 1 à 1000, 2000 mesures au plus) et fenêtre non bloquante ; `TuneMic.cs` / `Options.cs` niveau de tonalité immédiat et bouton Test (60 s) ; FTX-1 : maximum 470 MHz (9 chiffres), bandes 144 / 430 (BS P1 P2P3).
- Tests : sous-ensembles `HRL_ONLY=kw,y5,leg,civ,tci,menu,pick,ptt,maj,dead` verts (`lock` : 8 échecs `scopem` anciens ; échec journal « DX Cluster : trame lue » identique en 1.45). Non essayé sur postes réels.

## 1.45 — 2026-12-02

- **journal\JApp.cs** : `Connect` : si `db.mode` n'est plus « embedded » (perdu ou remplacé par « external ») alors que le moteur intégré et son journal existent, que le mot de passe du moteur (`emb.pass`) est connu, que la base visée est `127.0.0.1` sur le port du moteur et que personne n'écoute, le mode « embedded » est rétabli et le moteur est redémarré (cas « connexion au journal impossible : refusée 127.0.0.1:3307 »).
- **Updater.cs** : `AutoOn` par défaut à vrai (`maj.auto`) : la nouvelle version est proposée au démarrage sans avoir à cocher la case (les utilisateurs qui l'avaient décochée gardent leur choix).
- Non essayé sur le poste concerné.

## 1.44 — 2026-12-02

- **journal\Countries.cs** : `Load` ne lit plus que `cty.csv` (country-files.com) ; `Fetch(force)` : téléchargement si absent ou > `RefreshDays` (7) jours, comparaison au fichier existant (`LastChanged`, `LastOk`), écriture via .tmp ; au lancement en tâche de fond (`JApp.cs`) ; Countries.txt ignoré.
- **journal/LogbookForm.cs** : menu Journal > « Mise à jour Base de données des Pays » (`UpdateCountryDb`, messages « Base mise à jour » / « Base déjà à jour » / impossible) ; `cl.w` 227 et `cl.h` 131 par défaut.
- **journal\Cluster.cs** : double clic gauche sur un indicatif = `RigState.TuneBFn` (VFO B, `MainForm.cs`), clic simple différé du délai de double clic ; traits VFO coupés sous les indicatifs (`labels` dans `OnPaint`/`Cursor1`) ; défauts de première installation : cl.auto, cl.reco, cl.strip, cl.frames, cl.vfob = 1, cl.spotmin = 15.
- Non essayé sur poste réel.

## 1.43 — 2026-12-02

- **journal/LogbookForm.cs** : largeurs de colonnes plafonnées (2000 à la relecture de `lb.colw` et au bouton ↔, 20000 pour zoom et étirement de la dernière colonne) : corrige « la valeur 75475 n'est pas valide pour width ».
- **PmaxGuard.cs / Options.cs** : `Ft8Max(key)` (`cal.<poste>.pmaxft8w`, plafonné à Pmax) et `PmFor(key, ft8)` : seuil de la sécurité, de l'alerte et de la remontée quand la touche FT8/FT4 est active ; ligne dédiée dans la page « Réglage S-mètre puissance et Pmax » (page descendue, contrôles décalés).
- **MeterCal.cs** : `PFullAuto` (`cal.<poste>.pfullmode`, coche « Fonction du mode ») : `PFull` = Pmax, ou `Ft8Max` si `PmaxGuard.Ft8Now(key)` ; `Ver++` quand l'état FT8 change.
- **Ftdx10Menu.cs** : boutons Exporter/Importer (TXT) dans la fenêtre MENU du FTdx10 (`ExportTxt`/`ImportTxt`, `AllLines`, `Critical`) ; **Options.cs** : `Backup.HasMenu` inclut `ftdx10`, `ReadMenu10` (export global du menu interne).
- **journal\Cluster.cs** : `Chain`, `Rescue(n)` (`cl.rescue1/2`), `Loop(List<ClusterDef>)` : bascule sur le cluster suivant, retour au principal (test `Reachable` toutes les 2 min) ; liste par défaut `F4IAA|f4iaadx.ddns.net|7300||` ; deux listes dans `ClusterForm`.
- **journal\Countries.cs** : `LoadCty`, `Fetch` : téléchargement de cty.csv (country-files.com) dans `data\journal` si ni Countries.txt ni cty.csv (essai au démarrage 1×/jour en tâche de fond, ou à la demande depuis le journal) ; DXCC conservé.
- Non essayé sur poste réel ni vrai cluster ; plantage du journal non reproduit (correctif par plafonnement).

## 1.42 — 2026-12-01

- **src\PmaxGuard.cs** (nouveau, démarré dans MainForm à côté de RosGuard) : `Tick` toutes les 100 ms ; puissance = `Watts` (Po, étalonnage sans plafond `WattsOver`) ; dépassement = > Pmax + 5 W sur 2 lectures ; `NextPower` baisse RF Power (`RosGuard.PowerCtl`) toutes les 0,5 s ; remontée `RaiseTo` (visée 98 % de Pmax, +15 % max par pas, 0,35 s, si Po < 95 % de Pmax) jusqu'à `cap` (position la plus haute de RF Power vue) pendant 2 min après chaque baisse (`plain`) ou après l'activation de FT8/FT4 (`ftT`) ; messages `Notice` + `AlertLog` + `CatLog` ; alerte = 10 × (bip 700 Hz 60 ms + 20 ms) puis 1 s, seulement si une sécurité est active.
- **Options.cs** : page « Réglage S-mètre puissance et Pmax » : coches `cal.<poste>.pmaxlim`, `.pmaxalert`, `.pmaxft8` ; « Pleine déviation Échelle Po / Potentiomètre RF Power » (`pfull`).
- **SMeterImg.cs** : aiguille Po et image d'échelle `PoImg` utilisent `MeterCal.PFull` (comme le barregraphe) au lieu de `PMax`.
- **MainForm.cs** : `Version = "1.42"`, `PmaxGuard.Start`, bandeau `PmaxGuard.Notice`.
- Essayé par l'utilisateur : fonctionne (marge de 5 W et alerte conditionnelle ajoutées ensuite, non revérifiées).

## 1.41 — 2026-12-01

- **Rig.cs** : `Verify` (après `Seq` et après `SetRadio` d'une commande isolée) attend la fin de l'émission (`Tx`, 2 min au plus), relit la valeur (`AskPrefix` sur `c.Read`, groupe `v` de `c.Rx`) et renvoie ce que le poste n'a pas pris (4 essais ; `want` = dernier ordre par contrôle, les ordres remplacés ne sont pas renvoyés). Échec final : `CatLog` ERREUR + `AlertLog`. Exclus : Knob/Freq (coal), PTT, Action, TxOnly, sans Read/Rx, lecture morte.
- Non essayé sur un poste réel en émission.

## 1.40 — 2026-12-01

- **Gestion interface Bluetooth** (src\BtLink.cs, Options.cs) : boutons toujours actifs, y compris sans port COM (Candidates liste les interfaces USB Bluetooth, CycleAndReopen(null) redémarre l'interface seule) ; perte subite de liaison (bt.loss, bt.losssec) : WatchLoss rouvre le port après N s, nouvel essai toutes les N s ; alerte sonore (bt.beep, bt.beephz, bt.beepms, bt.beepgap, Console.Beep, bouton Tester) ; Bounded() : 2 min maximum par réinitialisation, abandon puis pause de 3 min (pauseUntil), essais suivants de 2 min.
- **Share.cs** : ShareLink.Reopen ne tient plus de verrou pendant la fermeture / réouverture (reopening : les envois au poste sont abandonnés), la face avant n'est plus bloquée.
- **CmdServer.cs** : « set … » refusé (ERROR) aussi pendant Rig.Reiniting ; perte de liaison : dernière fréquence conservée.
- **MainForm.cs** : fenêtre agrandie rouverte sur l'écran mémorisé (win.screen, DeviceName) si présent. **WinPlace.cs** (crochet WH_CBT / HCBT_ACTIVATE) : les fenêtres sans position mémorisée, même rattachées, sont replacées sur l'écran de la fenêtre principale à chaque affichage.
- Non essayés sur matériel : réinitialisation sur perte de liaison, alerte sonore, deux écrans.

## 1.39 — 2026-12-01

- **Envoi aux logs en ligne** (src\journal\Send.cs) : clic sur le libellé d'un service en erreur / refus = le rapport se place sur la ligne d'erreur suivante de ce service ; ajout au rapport sans déplacer l'ascenseur sauf s'il est déjà en bas (EM_GETFIRSTVISIBLELINE / EM_LINESCROLL).
- **Journal** : Affichage > « Masquer le « + » d'ajout de journal » (réglage log.hideplus, LogTabs.HidePlus).
- **Menu du poste** (src\MenuForm.cs) : « Télécharger » devient « Actualiser les valeurs du poste » ; boutons Exporter (TXT) / Importer (TXT) : en-tête ID-POSTE, POSTE, VARIANTE, NB-MENUS, DATE ; lignes `NNN=valeur   # nom | signification | valeurs possibles` ; import refusé si ID-POSTE, variante ou nombre de menus diffèrent ; menus critiques ignorés ; confirmation puis écriture avec relecture. Non essayé sur un vrai poste.

## 1.38 — 2026-11-30

- Molette d'accord (Widgets.HDial) : flèches métal dans les coins du bas (zone 16 % du côté) ; appui = un pas (Bump ±1), maintien 0,4 s puis répétition toutes les 90 ms dans le même sens (minuterie, relâchée au lever / Capture) ; fonctionne avec la télécommande Android 1.04 (doigt maintenu = appui continu).

## 1.37 — 2026-11-30

- **Télécommande : support interne de saisie de fréquence** (src\RemoteSrv.cs) : message client `Y` (capacités), demande `K` (identifiant, libellé, fréquence en Hz) à la place du clic sur un chiffre, réponse `Z` (identifiant, Hz) qui règle la fréquence si l'afficheur n'est pas verrouillé et dans les limites du poste. **La saisie au clavier est une fonction de l'application Android PhoneHamRadioLink** ; depuis sa version 1.03 elle règle la fréquence elle-même et n'utilise plus ce support, qui reste sans effet pour les autres clients (WebHamRadioLink, anciennes applications).

## 1.36 — 2026-11-30

- **Télécommande : accès par Internet chiffré (TLS)** pour le programme Windows **WebHamRadioLink** (https://github.com/F5pbgLudovic/WebHamRadioLink ; src\RemoteSrv.cs) : second port d'écoute chiffré en TLS 1.2 (Serveur > Télécommande Android > « Accès par Internet chiffré », port 7822 par défaut, « TLS seulement » = pas de liaison en clair), certificat auto-signé créé une fois (data\remote.pfx), empreinte SHA-256 affichée dans la fenêtre pour que le client la vérifie à la première connexion ; **identifiant** facultatif (clé HMAC = identifiant + mot de passe ; vide = comme avant, application Android inchangée) ; **blocage 10 minutes** d'une adresse après 5 mots de passe faux ; message V (reprise de l'image). Clés remote.user / remote.tls / remote.tlsport / remote.tlsonly / remote.fp.

## 1.35 — 2026-11-30

- Aide (MainForm.ShowHelp) : section « Télécommande Android » avec l'adresse du dépôt PhoneHamRadioLink ; boîte Oui / Non, Oui ouvre la page dans le navigateur.

## 1.34 — 2026-11-30

- **Télécommande Android** (src\RemoteSrv.cs ; application PhoneHamRadioLink, dépôt séparé : https://github.com/F5pbgLudovic/PhoneHamRadioLink) : bouton Serveur > case « Télécommande Android » (port 7820, mot de passe de 6 caractères au moins ; clés remote.on / remote.port / remote.pw). Le téléphone reçoit en paysage la face avant du poste affiché (JPEG, seulement quand elle change), rejoue ses touchers sur les vrais organes (clic, glisser, molette à deux doigts, appui long = clic droit ; les menus qui s'ouvriraient sur le PC s'affichent en liste sur le téléphone), reçoit le son de réception (carte son du poste) et peut émettre : PTT maintenu + micro du téléphone vers la carte son d'émission du poste. PTT relâché si l'appui n'est pas renouvelé (1,2 s), si la liaison tombe ou si le serveur s'arrête ; défi-réponse HMAC-SHA256 (le mot de passe ne circule pas). Refusés à distance : éteindre le poste, MENU, Mesure ROS.
- Application Android PhoneHamRadioLink (dépôt séparé : https://github.com/F5pbgLudovic/PhoneHamRadioLink) : ses nouveautés sont dans son propre CHANGELOG ; programme Windows WebHamRadioLink (dépôt séparé : https://github.com/F5pbgLudovic/WebHamRadioLink) : accès par Internet chiffré.
- RigMonitor : prise du son capturé (Tap) et mode source réseau (Feed).

## 1.33 — 2026-11-30

- Bandeau de titre noir à écriture claire (MainForm.DarkBar, DwmSetWindowAttribute 20 / 19 ; 35, 36, 34 sous Windows 11) ; Paramètres > Couleurs de l'interface : case « Bandeau de titre sombre » (titre.sombre, défaut oui) et couleurs fond / écriture (titre.fond, titre.texte, Windows 11 seulement) ; appliqué tout de suite à la fenêtre principale.

## 1.32 — 2026-11-30

- Mesure ROS (src\RosSweep.cs, Radios.AddRosMeasure) : touche locale « rosmeas » (FT-2000 au-dessus de TX BPF, FTdx10 au-dessus de TUNE, autres postes Yaesu/Kenwood/Elecraft CAT texte en place libre ; pas d'Icom/TCI). Balayage de la bande en cours, pas 10 kHz (5 kHz si bande < 60 kHz), fréquence relue par FA; (3 essais), 2 échecs = « Réessayer / Fin du test », courbe (vues Max 3 et > 3), survol à la souris, PDF écrit à la main (une page par vue), puissance de TUNE si activée.
- Gestion interface Bluetooth (src\BtLink.cs, Options.BtPage, Rig.ReopenLink, ShareLink.Reopen) : reprise de PartageCOM ; clés bt.on / bt.id / bt.auto / bt.hours ; désactivé d'office, activable seulement si le port COM est BTHENUM (WMI) ; réinit = réouverture du port, partage COM/TCP laissé ouvert (Rig.Reiniting masque « plus de réponse ») ; redémarrage du dongle (USBDeview ou PnP, administrateur).
- Carte son d'émission par poste (micro.carte.<poste>, repli sur l'ancien micro.carte) ; micro vers le poste muet hors PTT (MicRoute.TxActive) ; pages Micro vers le poste (état + micro + carte) et Bouton TUNE (carte seulement).
- Source du VOX : clic droit sur VOX et mention MICRO/DATA sous la touche (Widgets.VoxEx : FT-2000 EX148, FTdx10 EX030405, FT-991A EX142, FTdx5000 EX174, FTdx3000 EX180).
- FT8/FT4 : CmdServer « set/get button-select FT8 » et « set/get ft8 » ; touche ft8w restaurée au redémarrage (Rig.Connect).
- FT-991A DF5DP : os991, fs991, zi991, sc991 (commandes OS, FS, ZI, SC du manuel CAT) ; look des touches, boutons et vernier refait d'après la maquette.

## 1.31 — 2026-11-30

- Look acier brossé affiné d'après la maquette : touches (HBtn) plates bleu ardoise, actives bleu nuit à contour et texte orange, voyant à anneau ; boutons rotatifs (disque supersamplé, repère fin) ; vernier (couronne à rainures inclinées, anneau chromé en dégradé) ; src\Df5dpLook.cs, Widgets.cs.
- Touche FT8/FT4 (« ft8w ») : reste enfoncée après l'arrêt et le redémarrage du programme (Rig.Connect relit ft8w.<poste>) ; un nouveau clic rétablit l'état d'avant.

## 1.30 — 2026-11-30

- FT-991A DF5DP : nouveau look (boutons rotatifs et vernier en acier brossé dessinés par le code, logo YAESU FT-991A, colonne ON/OFF/MOX/TUNE refaite, touches DTMF et tuile CALL TONE en maquette sans commande, cadres sans titre) ; src\Df5dpLook.cs, Radios.Df5dpExtras. +6 Ko seulement.
- Paramètres > Look des boutons : acier brossé au choix pour chaque poste (clé look.metal.<poste>) ; défaut = oui pour le FT-991A DF5DP seulement, les autres postes ne changent pas.

## 1.29 — 2026-11-29

- Journal : redimensionner la colonne Commentaire ne ralentit plus (recalcul des hauteurs de lignes par tranches de 25 ms, pages visibles d'abord ; LogbookForm.ApplyHeights) ; RefreshKeep garde tallRows.
## 1.28 — 2026-11-29

- Journal : après un envoi en ligne, un export LoTW ou « marquer envoyé », la sélection reste en place (les lignes ne sont plus rechargées, seules les cellules sont relues ; F5 réduit une liste filtrée) pour corriger à la main les refus.
- Cluster : zone des trames = bargraphes d'activité des bandes 160 m à 70 cm (10 rectangles par bande, d'après les spots reçus dans la durée d'affichage ; bande du poste en rouge). Liés à la zone : trames masquées = bargraphes masqués. Classe BandMeter (Cluster.cs).

## 1.27 — 2026-11-28

**Touche FT8/FT4 (FT-2000, FTdx10, puis tous les Yaesu ayant les commandes)**
- Un clic : VFO en USB, TX BPF et WIDTH au plus large (FT-2000 : 4000 Hz, index 31 ; TX BPF 50-4000 par EX085 si disponible, sinon le plus large), SHIFT 0, NOTCH / CONTOUR / CLAR RX / CLAR TX / EXT-GND PA / DNF / DNR coupés, PROC et MIC EQ coupés (FTdx10) ; bouton rouge ; second clic = état et valeurs d'avant. Le bouton est verrouillé pendant l'envoi des commandes.
- Paramètres > Touche FT8/FT4 : une coche par fonction ; valeurs par défaut propres à chaque poste (FT-2000 = ancienne config, FTdx10 = la sienne, DNF/DNR cochés sur ces deux) ; bouton « Config par défaut ». Clés settings.ini : ft8w.opt.<poste>.<id> (FT-2000 : ft8w.opt.<id>), état sauvé ft8w.<poste>.
- FTdx10 : bouton TX BPF (EX010112 : 0 = 50~3050 Hz).

**Faces avant**
- S-mètre à aiguille (bigmeter) : tous les Yaesu, et Icom / Kenwood / Elecraft avec S + au moins 2 mesures TX (Radios.AddBig / BigOk) ; FTdx5000 remplace son galvanomètre (3 OLED conservés).
- TUNE / MENU / FT8 jamais à cheval sur un cadre (Radios.TuneFree) ; cadre ÉMISSION des anciens postes ; FT-2000 et FTdx10 non modifiés.
- Yaesu génération FT-2000 (FT-450D, 950, 991A, FTdx1200, 3000, 9000) : SHIFT / WIDTH / CONTOUR / SPLIT réécrits au format FT-2000 (YaesuFam.Gen2Fix ; split FT2 / FT3, lecture FT;). FT-991A DF5DP : bouton SPLIT + voyant ajoutés.

**Postes relus avec les manuels CAT** (aucun essai sur vrai poste ; rapports dans _hors-github\recherche-*.md et modifs-1.27-postes.md)
- Elecraft K3 / K3S / KX2 / KX3 / K4 / K2 : faces refaites (TX; RX; TQ;, SM; sans paramètre, bornes AG/RG/SQ/MG/PC/KS, K4 PC 3 chiffres + L/H) ; Kenwood : vumètres RM, TS-870 / TS-990 corrigés, TS-480/590/2000/890 complétés (ANT, TUNE, MONI, VOX, BK-IN, NB/NR, CW...) ; KenwoodExt.cs.
- Icom / Xiegu : commandes absentes du manuel retirées (IC-905, 7600, 746PRO, 718...), RIT signé (Civ.cs 2100+dddd), nouveaux réglages (PBT, NOTCH, BK-IN, ANTI-VOX, DRIVE, APF, TPF...) ; IcomExt.cs, CivMini.cs.
- Anciens Yaesu : FT-847 (plus de LK0, modes étroits, S-mètre 5 bits), FT-817/818/857/897 (VFO B / SPLIT lus en EEPROM, CLAR F5, CTCSS, relais ; SPLIT FT-857/897 lu à l'adresse paire EC ; aucune écriture EEPROM), FT-920 (SPLIT masque), FT-1000MP, FT-990, FT-100, FT-767GX, FT-736R ; FT-650 : mode par défaut USB (plus de blocage de 15 s) ; TCI : cadres RÉCEPTION / RÉGLAGES.

**Outils**
- Autotest : HRL_RADIO=ft950,ft991a lance seulement ces postes (l'autotest complet se fige dans certains environnements) ; HRL_ONLY=y5 / leg / kw / civ / tci.
- Échecs connus et anciens (1.26 aussi) : lock 8, pttall 19, share 1 (simulateur FTdx10 refuse SS04 / SS06 / EX010112).

## 1.26 — 2026-11-27

- **TUNE (FT-2000)** : EXT-GND PA (menu 146, sortie PTT vers l ampli) est coupé avant le TUNE puis rétabli à la fin ou à l arrêt ; sans effet sur les autres postes (aucun réglage équivalent dans leurs menus CAT, FTdx10 compris).

## 1.25 — 2026-11-27

- **Fenêtre** : principale réductible jusqu à 220 px de large (au lieu de 900), tous les éléments gardant leurs proportions.

## 1.24 — 2026-11-27

**Boutons de volume**
- Clic gauche (sans glisser) sur AF, AF SUB ou VOLUME (TCI) : coupe ce bouton seulement (« MUTE » affiché) ; nouveau clic = valeur d'avant. Pour AF avec écoute sur le PC, c'est le volume de l'écoute qui est coupé. Valeur gardée dans settings.ini (afmute.<poste>.<bouton>).

**FTdx10**
- Bouton LEVEL du scope (-30 à +30 dB, SS04) à droite de DNR niv. ; bouton SCOPE CENTER / CURSOR / FIX (SS06, clic gauche suivant, clic droit précédent, aspect 3DSS ou W/F conservé) sous CLAR RX. Essai sur poste réel à faire.
- S-mètre à aiguille : l'aiguille ALC suit la barre (0 à gauche, 50 = limite blanc/bleu, 100 à droite) ; l'aiguille VDD suit la barre (13,8 V sur le repère).

**Fenêtres**
- Les fenêtres d'étalonnage (Po, vumètres, ROS, boutons) ne bloquent plus la fenêtre principale : on peut faire un PTT pendant l'étalonnage.

## 1.23 — 2026-11-26

**Mise à jour**
- Le téléchargement se fait en tâche de fond (plus de boucle DoEvents) : la fenêtre ne se fige plus. Cause de l'erreur Windows « page de garde pour la pile » vue en 1.9 -> 1.22 non établie ; à surveiller.

## 1.22 — 2026-11-26

**Serveur de commande**
- FT-2000 : MD03; / MD07; se comportent comme la touche CW du poste ; le serveur relit le mode réel 450 ms après et renvoie l'ordre une fois si besoin.

## 1.21 — 2026-11-26

**Serveur de commande**
- Mode du VFO B : get dropdown-text Mode2, get dropdown-list Mode2, set dropdown Mode2 X (demandé pour ColibrinanoLink).

## 1.20 — 2026-11-26

**Journal**
- Affichage > « Masquer le journal X » (une ligne par journal) : l'onglet disparaît de la barre ; un journal reste toujours affiché (masquer le dernier visible démasque le premier autre journal créé ; masquer le journal en cours bascule sur le premier visible).

**Serveur de commande**
- Serveur HRD DDE pour HDSDR (case dans la fenêtre Serveur) : HDSDR (RF Front-End « controlled by HRD (DDE) ») suit le poste (fréquence, mode, émission) et lui renvoie ses changements de fréquence. Service HRD_RADIO_000, sujet HRD_CAT, éléments HRD_HERTZ / HRD_MODE / HRD_TX ; ordres reçus en UTF-16 « freq N ». L'émission n'est jamais commandée par DDE. Testé sur le simulateur FT-2000 seulement.
- Mode HamRadioLink.exe --ddeprobe : journalise ce qu'un client DDE demande.

## 1.19 — 2026-11-25

**Journal**
- **Outils > Nettoyer « Incoming » (QRZ.com)** (tout à la fin du menu) : fonction de QRZLogExport sans ses autres onglets. Ouvre QRZ dans Edge (même profil que QRZLogExport, connexion conservée) et rejette, après confirmation, les demandes de la liste « Incoming » dont le QSO a plus de N jours (motif « Not in my logbook »). Barre de progression, bouton Arrêter, arrêt après 3 échecs de suite.
- **Loupe** : case « Mot entier (rien devant, rien derrière) ». Pour le champ « Texte », la recherche parcourt maintenant les cellules affichées, ligne par ligne, de gauche à droite en descendant, et s'arrête à la première trouvée (après « ▲ Début », elle commence par la première cellule) ; les colonnes « xxx sent » (Yes/No) sont donc trouvées.
- **Marquer envoyé / non envoyé** sur une très grande sélection : fenêtre de progression (annulable) pendant la lecture de la sélection.
- **Fenêtres** : la loupe, la fenêtre d'envoi, les alertes, les clusters, Online services, le rotor, les diplômes, la fenêtre d'un QSO et les fenêtres de progression s'ouvrent sur l'écran du journal.
- **Envoi à tous les logs** : la case « Seulement les xxx QSO sélectionnés » est cochée d'office quand des lignes sont sélectionnées ; si tout est déjà marqué envoyé, la fenêtre l'indique (« rien à envoyer, tous déjà marqués envoyés ») et une ligne donne le nombre de QSO ignorés avec un exemple.

## 1.18 — 2026-11-25

**World Radio League** : envoi QSO par QSO (`POST /v1/contacts`, 60 écritures/min, 5 000/jour) au lieu d'un import ADIF par lot (limité à 20 par jour). Doublons comptés comme déjà présents, pause automatique si la limite par minute est atteinte. Les autres envois en ligne ne changent pas.

**Fenêtre d envoi** : progression par lots de 10 pour World Radio League avec le nombre réel envoyé et refusé ; message « rien à envoyer, tous déjà marqués envoyés » au lieu de « 0 / 0 terminé » ; ligne indiquant les QSO ignorés ; dans « Envoyer à tous les logs en ligne », la case « Seulement les xxx QSO sélectionnés » est cochée d office quand des lignes sont sélectionnées.

## 1.17 — 2026-11-25

**Port COM virtuel (SDRLink, WSJT-X…) — plus de pertes de liaison**
- `ShareLink` : l'écriture vers le port virtuel se fait dans un fil à part (`Writer`, file `outQ`, `WriteTimeout` 500 ms). Si le logiciel de l'autre côté ne lit plus, les données sont abandonnées (événement « ne lit plus » au journal CAT) et la lecture du poste n'est plus jamais bloquée.

**Grand S-mètre à aiguille**
- Ligne sous l'aiguille, en jaune : `Po:  47W   SWR:  1.5   S9+10dB` — « Po: », « SWR: » et « S » restent fixes, seules les valeurs changent (Po / SWR « — » en réception). Couleur : Paramètres > Couleurs > « Valeurs du S-mètre à aiguille (jaune) » (`T.SVal`, thème n° 18).
- Case **SUB (VFO-B)** : rapport S du récepteur secondaire en jaune après le titre + mini-barregraphe de la hauteur du texte, arrêté avant le « Hz ». Seulement quand l'aiguille est affichée et que le poste lit un S secondaire (`sm1`) : FT-2000, FTdx5000, **FTdx101D/MP, FTdx9000** (`SM1;` 000-255), **TS-2000 / TS-B2000** (`SM1;` 0-15) — `SubS()` dans `YaesuFam.cs` / `KenwoodFam.cs`, élément caché (visible en vue config).
- **Échelle Po** : l'image `doc\smeter\PO0.png` (échelle des watts effacée) reçoit une graduation 0 → puissance max du poste (Paramètres > Réglage S-mètre puissance), loi en racine carrée comme l'image d'origine (`PoImg`) ; l'aiguille indique les watts réels (étalonnage `MeterCal.Watts`). 100 W : 0 10 25 50 100 ; 200 W : 0 20 50 100 200.
- **Vdd** : puissance max ≥ 200 W → image `VDD50.png` (« 50 » au lieu de « 13.8 ») et aiguille sur le repère à 50 V.
- En émission, le **S MAIN** retombe à zéro (comme le S sub) pour les postes qui ont un vumètre Po séparé ; la ligne affiche « S0 ».

**FT-2000 (famille `Dual`)** : la réponse `TX3;` (émission radio + CAT) est reconnue comme émission (PTT et voyant TX) ; avant, Po et le S-mètre restaient figés.

**Journal des commandes CAT** : au plafond de 25 Mo il est réinitialisé (l'ancien reste en `.prev`) au lieu de s'arrêter d'écrire ; jamais plus de **24 h** d'archives (purge au démarrage, au changement de jour, toutes les 10 min) ; le réglage « Conserver (jours) » est retiré.

**Fenêtres** : télécommande et journal s'ouvrent en plein écran au tout premier démarrage, puis à la taille/position de la dernière fermeture (`win.x/y/w/h/max`).

**Journal — RST téléphonie** : 59+5, 59+10, 59+15 … 59+55, 59+60 (pas de 5 dB).

## 1.16 — 2026-11-24

**Journal — colonne Commentaire**
- Les commentaires longs passent à la ligne (entre deux mots, jamais au milieu) à la largeur de la colonne ; la ligne du contact s'agrandit selon le nombre de lignes (`ApplyHeights`, hauteurs calculées par page chargée, minuteur 80 ms).
- Réduire ou élargir la colonne, changer le zoom ou cliquer sur **↔** recalcule les hauteurs. Avec ↔ la colonne Commentaire est limitée à environ 70 caractères de large (`CommentCap`) ; en dernière colonne elle ne s'étire plus au-delà.
- Les autres colonnes ne changent pas.

## 1.15 — 2026-11-24

**Journal — Outils > Vérifier les doublons** (dernière ligne du menu, après un séparateur)
- Doublon = même indicatif, même bande (ou bande vide d'un côté), heures de début à ± 120 s. Le mode, la fréquence et le RST ne comptent pas.
- On garde le contact le plus renseigné ; les champs qui lui manquent sont repris de l'autre (en cas de valeurs différentes, celle du gardé reste) ; l'autre est supprimé.
- **Rien n'est supprimé avant votre accord** : une fenêtre de rapport (ascenseurs, une ligne par doublon : indicatif, heure, bande, id gardé, id supprimé, champs reportés) s'ouvre ; un clic sur une ligne place le journal sur le contact gardé (à droite de « supprimé » : sur le supprimé). Bouton rouge **Supprimer les doublons** (+ confirmation), ou **Fermer sans supprimer**. Rapport aussi enregistré dans `data\doublons-AAAAMMJJ-HHMMSS.txt`.
- La suppression est définitive : faire une sauvegarde ADIF avant.

**Publication** : la release doit contenir `HamRadioLink.exe` (nom exigé par la mise à jour automatique) en plus du zip.
## 1.14 — 2026-11-24

**Thèmes du journal**
- 115 thèmes (20 divers, 20 à police à chasse fixe de type éditeur de code, 20 à dominante bleue, 2 rouges), **classés du plus clair (n°1, jour) au plus sombre (nuit)** et renumérotés ; le choix mémorisé suit le thème (identifiant stable `Id`).
- Boutons de la barre du journal : couleur de texte corrigée, contraste minimal 4,5 (`Legible`), bouton rouge `Tag="red"`.
- Fenêtre des couleurs : **Créer un nouveau thème…**, **Exporter ce thème…** (`.hrltheme`), **Supprimer ce thème** ; fenêtre des thèmes : **Importer un thème…**. Thèmes personnels dans `data\themes\*.hrltheme`.

**Fenêtre Add du journal**
- **Azimut** à droite de la distance (locator du contact, sinon centre du pays, depuis votre locator).
- Heure de fin : suit l'horloge du PC tant que « now » est cochée (par défaut pour un nouveau contact) ; décochée à la réouverture d'un contact, recocher relance l'horloge.
- Bouton **Rotor** (visible seulement si un rotor est réellement présent) : oriente l'antenne vers le correspondant.

**Menu Rotor du journal** (à droite de Thèmes) : GS-232 (Yaesu), DCU / Hy-Gain, SPID, Easycomm, serveur réseau (rotctld), plus de 40 modèles (Yaesu, WiMo, etc.) ; aller à un azimut, chemin long, STOP, suivi automatique du contact, fenêtre d'**étalonnage** séparée (bouton rouge, confirmation OK / Annuler, réglage direct ou guidé). Protocoles Hy-Gain / SPID / Easycomm non essayés sur matériel. Aucune fenêtre bloquante.

**Mise à jour** : seule la version précédente est conservée (`HamRadioLink-x.y.exe`), les plus anciennes sont supprimées au démarrage.

**FT-2000**
- Fenêtre des menus : relecture automatique des menus visibles à l'ouverture, au défilement et toutes les 5 s (« Lecture en cours… »), sans bloquer.
- Nouveau bouton **EXT-GND PA** sous KEYER (menu 146, lu toutes les 6 s).


## 1.13 — 2026-11-23

**Exports : un contact défectueux n'arrête plus rien**
- Export ADIF (fichier, sauvegarde) : un contact qui fait échouer l'écriture est ignoré, les autres sont exportés ; le message final indique le nombre de contacts ignorés.
- Envois en ligne QRZ.com, HRDLog.net, HamQTH et eQSL : un contact refusé ou en erreur est compté et l'envoi continue ; l'erreur n'est affichée en entier que si aucun contact n'est passé.
- Un contact refusé est marqué **No** dans la colonne « envoyé » du service (eQSL : colonne de la base à `N` ; QRZ, HRDLog, HamQTH : non envoyé) ; il sera réessayé à l'envoi suivant.

## 1.12 — 2026-11-23

**Import ADIF : fréquences OPSLOG (erreur « out of range value for column col_freq »)**
- La fréquence du fichier est lue en MHz, en kHz ou en Hz selon la bande du contact (champ BAND) ; sans bande, 1000 à 99999 = kHz, 100000 et plus = Hz ; la virgule décimale est acceptée.
- Une fréquence incompatible avec la bande (saisie erronée) ou au-delà de 2,147 GHz (colonne entière 32 bits) n'est plus enregistrée et ne bloque plus l'import : la valeur d'origine est ajoutée au commentaire (« [FREQ … ?] »).
- Essais du journal complétés ; l'essai de connexion CI-V simulée attend maintenant la lecture de l'identifiant (échecs au hasard sur machine chargée).

## 1.11 — 2026-11-23

**Égaliseur audio (émission et réception)**
- Toujours 10 curseurs, mais le spectre s'arrête à **10 kHz** : 50, 100, 200, 400, 800 Hz, 1,6, 3,15, 5, 7, 10 kHz (courbe de 20 Hz à 12 kHz). Préréglages réécrits. Les anciens réglages de bandes ne sont pas repris (clés `fx.*.h0..h9`), l'égaliseur repart à plat.
- **Échelle corrigée** : monter un curseur = gain (+), le descendre = atténuation (l'ancien sens était inversé).

## 1.10 — 2026-11-23

**Noise gate à l'émission** (fenêtre de l'égaliseur audio, onglet Émission, sous le compresseur) : coupe le bruit entre les mots. Réglages : seuil, atténuation, attaque, maintien, relâche. Ordre de la chaîne d'émission : noise gate, égaliseur 10 bandes, compresseur / limiteur. Essai `--fxtest` complété (signal sous / sur le seuil).

## 1.9 — 2026-11-23

**Égaliseur audio 10 bandes sur le PC (émission et réception)**
- **Émission** : clic droit sur PTT > « Égaliseur 10 bandes + compresseur / limiteur (émission)… ». S'applique au micro envoyé au poste (case « Micro du PC vers le poste »). Égaliseur 31 Hz à 16 kHz (±12 dB) puis compresseur / limiteur (seuil, rapport, gain de sortie, plafond, attaque, relâche) avec affichage de la réduction de gain.
- **Réception** : clic droit sur le volume AF (ou sur PTT) > « Égaliseur 10 bandes (réception)… ». S'applique au son du poste rejoué sur le PC (case « Écouter la réception du poste sur le PC »).
- Une seule fenêtre non bloquante (choix Émission / Réception), courbe de réponse en direct, préréglages (voix claire, graves coupés, chaleureux, aigus adoucis, DX), clic droit sur un curseur = remise à 0. Réglages mémorisés (fx.tx.* / fx.rx.*), communs à tous les postes.
- Ne change rien au micro branché directement sur le poste ni au haut-parleur du poste.
- Essai automatique `--fxtest=dossier` (gains mesurés sur sinus, compresseur, limiteur, fenêtre).


## 1.8 — 2026-11-23

**FTdx10 (et autres postes) : nouvelles fenêtres et réglages**
- **Touche MENU** (entre METER et TUNE) : fenêtre non bloquante qui reprend l'organisation du menu du poste (page MENU RAPIDE, puis RADIO / CW / OPERATION / DISPLAY SETTING et leurs sous-pages, 197 lignes d'après le manuel CAT). Valeurs lues dans le poste, modifiables, relues toutes les 5 s ; un refus du poste est annoncé par un bandeau rouge. Hauteur maximale de l'écran.
- **Égaliseur micro** (clic droit sur MIC EQ) : trois bandes (fréquence, gain, largeur), jeu « PROC éteint / allumé », filtre d'émission SSB, courbe de correction en direct (lignes ou barres), « Restore old menu settings ». Constaté : le poste refuse par CAT les gains sous −10 dB (défaut connu du firmware) ; la fenêtre affiche tout de même les valeurs −11 à −20 réglées sur le poste et signale le refus.
- **NB** (clic droit) : niveau, largeur et réjection ; **DNR** (clic droit) : niveau. Valeurs réelles lues à l'ouverture.
- **VOX** (clic droit) : source micro / data ; **MOX** (clic droit) : mêmes réglages que PTT (délai de sécurité) ; **NOTCH** : clic droit = largeur large / étroite (affichée sur la touche) ; clic gauche sur le mode du VFO B = liste des modes ; **bouton 70** (début de la bande 70 MHz, remplace GEN) ; bouton **PAS** : clic gauche = suivant, clic droit = précédent, Ctrl + clic droit = verrou ; « NAR » aligné sur la ligne du mode.
- **CLAR RX et CLAR TX indépendants** (le poste n'a qu'un décalage : le programme garde les deux positions et envoie celle du bouton tourné), touche **CLEAR CLAR**, molette rapide = pas de 100 Hz.
- **Grand S-mètre à aiguille** (FTdx10 et FT-2000, ajout possible à tout poste par le bouton « S-mètre » de la vue config) : fond = image de l'afficheur pour la fonction de METER (PO, COMP, ALC, VDD, ID, SWR), aiguille redessinée (réception : signal ; émission : mesure choisie). Clic droit sur un vumètre de gauche = le remplacer par le S-mètre (et inversement), clic gauche = fonction suivante. Les retouches de l'aiguille de repos sont dessinées à la main.
- **Étalonnage du ROS** (roue crantée > Alerte ROS, tout en bas, tous les postes) : plusieurs mesures ou « Passer », extrapolation ; l'alerte ROS et les vumètres l'utilisent. Étalonnage de WIDTH tous les 100 Hz (200 à 4000 Hz).
- **Au démarrage** : tant que tous les paramètres du poste ne sont pas lus, aucune commande n'est envoyée (statut « Lecture des paramètres… n/N ») ; les positions de la dernière session s'affichent tout de suite (fichier `etat-<poste>.txt`). Une lecture refusée est retentée toutes les 15 s.
- **FT8 / PROC** : l'état d'avant FT8 (PROC, niveau de PROC, MIC EQ, mode) est mémorisé sur disque, même si le programme est arrêté pendant FT8 ; le bouton FT8 s'affiche enfoncé au redémarrage. Constaté sur le FTdx10 : PROC coupé, le poste lit 000 et revient à son niveau de menu s'il n'est pas réécrit.
- **Dispositions par défaut intégrées** : FTdx10 (rangée ATT à MODE VFO-B alignée et centrée, CLAR sous NOTCH/CONT…) et FT-2000 (rangée ATT à NAR B centrée dans « ÉCRAN », cinq potentiomètres rentrés dans leur cadre) ; étalonnages FT-2000 et FTdx10 intégrés (plus de fichier à part).

**Journal**
- **Fenêtre Add** : RST proposés par mode (phonie 51 à 59 puis 59+10 à 59+60, CW et modes à clavier 519 à 599, modes WSJT en dB, SSTV en RSV) ; thème propre à la fenêtre ; libellés et champs DXCC / CQ / ITU recadrés ; boutons à coins lissés dans tous les thèmes arrondis.
- **Sauvegarde / restauration de la base** (Fichier) : fichier .sql daté par journal, dossier au choix, nombre de copies conservé, sauvegarde automatique (fermeture / jour / semaine / mois, désactivable) ; restauration depuis le dossier des sauvegardes ou un autre chemin, avec sauvegarde préalable. « Moteur MariaDB » masqué hors moteur intégré.
- **Fichier** réorganisé ; « Importer un ADIF » demande le journal quand il y en a plusieurs ; **journal de destination des QSO reçus** réglable dans Réglages des ports ; touche loupe carrée ; raccourcis des menus affichés dans leur colonne.
- **Services en ligne** : case « Ne pas transmettre les commentaires » (tous les envois).

**Divers** : correction des étapes d'étalonnage de CONT et RF PWR (supprimées par erreur pendant le développement) ; essais automatiques élargis (cohérence des 126 postes, ROS, S-mètre).
## 1.7 — 2026-11-23

- **Club Log : envoi avec un jeton personnel** : Club Log ne demande plus de clé API de logiciel (ni d'e-mail ni de mot de passe). Dans **Outils > Online services**, saisir son **indicatif** et son **jeton** « cl_… » (à créer sur clublog.org > Settings > API > Create token, affiché une seule fois). Les QSO partent par lots de 50 vers l'API REST de Club Log ; les doublons sont comptés, un jeton refusé (401) ou un indicatif étranger au compte (403) arrête l'envoi. Non essayé avec un vrai compte.
- **Volume de l'écoute sur le PC** : quand « Couper le haut-parleur du poste » est actif, le bouton de volume (AF) règle le volume du son joué sur le PC ; le poste reste à 0 et retrouve son volume d'origine à la désactivation ou à l'arrêt du programme.
- **Réception du poste sur le PC** : clic droit sur le bouton de volume (AF) d'un poste > Écouter la réception sur le PC, carte son du poste, « Couper le haut-parleur du poste (le son reste sur le PC) ». Non essayé sur un vrai poste.
- **Loupe de recherche** dans la barre d'outils, après « Refaire » (boutons « Début », « Précédent », « Suivant » ; une date absente mène à la date la plus proche) : fenêtre non bloquante avec le choix du champ (date du QSO, indicatif, texte libre : nom, QTH, commentaire…), la valeur, et « Précédent » / « Suivant » qui montent et descendent dans le tableau (ordre et filtre courants, retour au début/à la fin signalé ; Entrée = suivant, Maj+Entrée = précédent).
- **Largeur des colonnes réglable sur toute la hauteur** (bord droit d'une colonne saisissable dans les lignes, pas seulement dans l'en-tête) ; déplacement visuel des colonnes (la colonne suit la souris, les autres s'écartent).
- **Un seul envoi à la fois** : un envoi automatique qui tombe pendant un envoi manuel (ou l'inverse) attend son tour (retenté toutes les 15 s côté automatique, message d'attente côté manuel), sans conflit ni doublon.
- **Colonnes du journal déplaçables** : maintenir le clic sur un en-tête et glisser (la colonne entière suit la souris, les autres s'écartent) ; l'ordre est enregistré et retrouvé au démarrage (un simple clic sur l'en-tête trie la liste, sans rien modifier).
- **Fenêtres du journal non bloquantes** : réglages (Station, DX Cluster, Alerte, Langue, Ports, Moteur, Base, Importer / partager), Envoi automatique et « Envoyer à tous » s'ouvrent sans bloquer le journal ; une seule fenêtre de chaque sorte à la fois. Les questions rapides (Renommer, Supprimer, filtres, fichiers) restent modales.
- **Bouton « Alertes » (panneau danger)** juste après le « ? » de la fenêtre de commande, pour tous les postes : éteint s'il n'y a pas de nouveau message, allumé (rouge) sinon. Un clic ouvre les messages horodatés (perte de liaison, alerte ROS avec la valeur du ROS détecté, carte son indisponible…), la plus récente en haut ; OK en bas, et « Effacer » à côté. Consulter les messages éteint le bouton ; ils sont conservés 7 jours puis effacés automatiquement (fichier alertes.txt du dossier data).
- **World Radio League** (clé API : Integrations > Developer API ; envoi d'un fichier ADIF en 3 étapes), avec sa colonne « WRL sent », ses entrées de menu, les boutons « Demander une clé » et « Aide ».
- **Envoyer à tous les logs en ligne** ouvre une fenêtre : services avec coche (les non réglés sont grisés), date de départ (jusqu'à aujourd'hui), option « ignorer les QSO déjà envoyés », option « seulement la sélection ».
- **Outils > Envoi automatique** : envoi automatique des nouveaux contacts (saisis ou reçus de WSJT-X…), services cochés, délai au choix (instantané, 30 min, 1 h, 2 h, à la fermeture du log). La mémoire (dernier contact traité, heure du dernier envoi) est dans settings.ini : un redémarrage reprend l'envoi interrompu sans repartir du début du journal. Non essayé avec de vrais comptes.
- **Nouveaux services d'envoi : HRDLog.net, QRZCQ.com, HamQTH** (réglages dans Online services, menus Envoyer/Marquer, colonnes « HRDLog sent », « QRZCQ sent », « HamQTH sent » comme Club Log). Non essayés sur de vrais comptes ; le format HRDLog n'est pas publié par le service (à confirmer).
- **Fenêtre d'envoi** : barre de progression propre à chaque service (sur ses seuls QSO à envoyer) et question de confirmation avant d'interrompre des transferts en cours.
- **Envois en ligne par sessions de 100 QSO** (tous les services, actuels et futurs) : la liste est découpée en séries de 100 indicatifs, avec 3 s de pause entre deux sessions, pour respecter les limites des services en ligne ; l'annulation reste possible pendant la pause. Boutons **Demander un jeton** et **Aide** (non bloquants) dans Online services.

## 1.6 — 2026-11-21

- **Dispositions de postes intégrées à l'exe** : FT-991A DF5DP (positions des touches et libellé « Signal »), FTdx10 (SHIFT, WIDTH, NOTCH F), FTdx5000 (FA, MD1), FT-2000 (TUNE MIC) ne dépendent plus de fichiers du dossier data ; ce sont les dispositions par défaut partout.
- **Correction FT-991A / FT-991A DF5DP inversés** : au premier démarrage, les anciens fichiers data\ft991a*.layout.ini / .cat.ini (qui pouvaient être inversés) sont rangés une seule fois dans data\ancien-ft991a. Vos modifications ultérieures (Valider) restent enregistrées dans data comme avant, seules les différences avec la disposition par défaut.

## 1.5 — 2026-11-21

- **Journal (LOG) traduit en 23 langues** (les mêmes que SDRLink ; français par défaut) : **Configuration > Langue / Language...**, appliquée à la réouverture du journal. Seul le journal est traduit (pas la télécommande). Traductions non relues par des locuteurs natifs.
- **Cluster** : liste déroulante **5 à 30 min** (pas de 5) à côté de « Auto » : durée d'affichage des spots près de la réglette.
- **Thèmes** : 13 nouveaux (n°41 à 53, modernes : Tokyo Night, Catppuccin, Monokai, Gruvbox, One Dark, Rosé Pine…) ; **Thèmes** ouvre une fenêtre qui reste ouverte (changement immédiat à chaque clic, molette, ascenseur, bouton « Personnaliser » toujours visible ; clic ailleurs ou Échap = fermer).
- **Changer la bande / fréquence** de plusieurs QSO sélectionnés (clic droit) : FT8 = fréquence FT8 de la bande, autres modes = début de bande (160 m à 70 cm).
- **Annuler / Refaire** : boutons ↶ ↷ après ↔ (Ctrl+Z / Ctrl+Y), 50 opérations (ajout, modification, suppression).
- **Tableau** : Ctrl+C copier, Ctrl+X couper, Ctrl+V coller des lignes, Ctrl+A tout sélectionner ; **Ctrl+N** ajoute un QSO (avant : Ctrl+A). **Entrée** valide la fenêtre d'ajout.
- Menu Édition : Couper / Coller en français.
- **Serveur de commande** : les ordres « set » (fréquence, mode…) sont refusés (ERROR) quand le poste n'est pas connecté ; le logiciel client le sait et le poste garde sa dernière fréquence. Écrit dans le journal des commandes.
- Test du journal : annulation / refaire, langues (36 vérifications, à lancer à part avec un moteur MariaDB : `HRL_ONLY=journal HRL_ENGINE=<dossier MariaDB>`).

## 1.4 — 2026-11-21

- **FTdx10** : bouton **MIC EQ** (égaliseur du micro, commande PR1) ; la touche **PROC** retrouve son niveau quand on la rallume (aussi sur les FT-2000 / FTdx5000 et la famille FTdx10) ; bouton **FT8/FT4...** dans la grille des modes, à droite de DATA-FM-N : passe en USB, coupe PROC et MIC EQ s'ils étaient actifs, puis au retour (clic de nouveau, ou choix d'un autre mode) remet le mode d'avant, PROC (avec son niveau) et MIC EQ. Les ordres partent à la suite avec 350 ms entre chacun (le poste en laissait tomber). Le bouton prend la case libre de la grille sur tout poste Yaesu dont le nombre de modes est impair ; pas de bouton s'il n'y a pas de case libre (FT-991A : 14 modes).
- **Nouveau poste « Yaesu FT-991A DF5DP »** : copie conforme du FT-991A avec ses propres fichiers (`data\ft991a-df5dp.*`) pour deux affichages distincts ; clic droit sur CTCSS ENC / FREQ CTCSS / CODE DCS = liste de toutes les valeurs, Ctrl + clic droit = verrouiller.
- **Fréquence sur 9 chiffres** pour les postes qui montent au-delà de 100 MHz (145.600.000 s'affichait 14.560.000).
- **Listes longues** (plus de 20 valeurs : CTCSS, DCS…) : fenêtre avec ascenseur et molette au clic droit.
- **Bouton TUNE** : case « Changer la puissance pendant le TUNE, puis la remettre » (Paramètres > TUNE, tous les postes) : la puissance de consigne est envoyée tout de suite, le TUNE démarre 0,7 s après, la puissance d'avant est remise à la fin ou à l'arrêt.
- **Création de paire com0com** : en cas d'échec, la réponse de com0com est écrite dans le journal et affichée avec des pistes pour Windows 11 (intégrité de la mémoire, pilote non autorisé).
- Simulateur de test : PR1 ; test du bouton MENU : 7 postes.

## 1.3 — 2026-11-20

- **FT-991A** (remarques d'un utilisateur) : boutons de bande **144** et **430 MHz** ; potentiomètre **CLAR** (RC / RU / RD, par pas de 10 Hz, lu avec IF) ; potentiomètre **DT GAIN** (menu 073) ; bouton **MIC EQ** (PR1) ; **CTCSS / DCS** (mode, fréquence CTCSS 67,0 à 254,1 Hz, code DCS) ; **C4FM TX (AMS)** (menu 090). Le reste du C4FM (GM, écran propre) n'a pas de commande CAT : non reproduit. Le potentiomètre CLAR par RC / RU / RD est aussi rendu aux autres postes dont le catalogue n'a pas la commande CF.

## 1.2 — 2026-11-20

- **Étendu à tous les postes** : échelles des vumètres d'émission (Po en watts, SWR 1 à ∞, ALC bleu / rouge, COMP en dB, Id en A, Vdd en V) avec puissance max par poste, étalonnage du wattmètre, des autres vumètres, de Width / CONT / RF PWR (Paramètres), bouton **Aligner** et bloc LIAISON masqué en vue config, zoom du texte du LOG, **menu interne du poste** (bouton MENU, commande EX) pour les 6 postes Yaesu qui le permettent (FT-2000 : 149 menus ; FT-950, FT-991A, FTdx3000 : noms et valeurs possibles du manuel ; FT-450, FTdx5000 : numéros seuls), avec bandeau rouge d'avertissement.
- **Réglages d'origine du FT-2000 / FT-2000D** : disposition des boutons, étalonnages (Po, RF PWR, SWR, ALC, Id, Vdd, Width), puissance max 200 W avec pleine déviation Po à 100 W, noms de menus relevés sur le poste, délai de sécurité TX de 30 s. Réglages d'origine du programme : alerte ROS (seuil 2, délai 0,3 s, bips 50 ms, chute de puissance à 0 %, test en VOX), TUNE à 15 % en VOX, maintien des vumètres 10 s, molette 1 %.
- **Mise à jour** (Paramètres ⚙ > Mise à jour) : case « Mise à jour automatique » (au démarrage, vérifie la dernière version GitHub ; silence si à jour, sinon propose) et bouton « Vérifier et mettre à jour maintenant ». Un clic suffit : copie de sécurité des réglages (datasauvegarde-avant-MAJ-…), téléchargement, remplacement du programme, redémarrage. Seul l'exe est remplacé : réglages, dispositions, commandes et journal restent en place ; cases pour les conserver ou repartir des valeurs d'origine ; l'ancien programme est gardé sous HamRadioLink-<version>.exe.
- **Alerte ROS** : elle s'éteint toute seule quand le ROS repasse sous le seuil (ou que l'émission s'arrête), après un délai réglable (0,5 à 30 s, 1,5 s par défaut) ; la puissance est alors rétablie à sa valeur nominale, sauf si la case « Laisser la puissance réduite de sécurité » est cochée ; un message l'indique. Le bouton « Test : TUNE 1500 Hz à la puissance de sécurité » devient rouge pendant l'émission. Le pourcentage de puissance de sécurité se règle avec une réglette de 0 % (minimum du poste) à 100 % (puissance réglée), linéaire entre les deux, et est appliqué aussitôt au poste, même en pleine alerte ou pendant le test d'émission.
- **Réglage S-mètre puissance** (Paramètres, tous les postes ayant ces vumètres ; le FT-2000 garde comme réglages d'origine l'étalonnage relevé : 200 W, échelle Po à 50 W) : puissance maximale de l'émetteur et étalonnage du wattmètre palier par palier (10, 20, … jusqu'à la puissance max, 200 W maximum) ; échelles des vumètres : Po en watts jusqu'à la puissance max, SWR de 1 à ∞ (3 au milieu), ALC bleu puis rouge à partir du milieu, COMP 0 / 10 / 30 dB, Id jusqu'à 15 A, Vdd jusqu'à 50 V (200 W) ou 15 V (nominal 13,8 V). La pleine déviation de l'échelle Po peut être choisie plus petite que la puissance max (par ex. 50 W sur un poste 200 W) sans refaire l'étalonnage. **Réglage autres S-mètres** : étalonnage de SWR, ALC, COMP, Id et Vdd (valeur réelle lue sur le poste saisie à chaque point, échelle extrapolée ; le ROS est interpolé sur le coefficient de réflexion). **Réglage Width / RF PWR** (FT-2000) : le bouton WIDTH affiche la largeur de filtre en Hz (position 1 = 200 Hz, 16 = 2400 Hz, 31 = 4000 Hz, étalonnable de 200 en 200 Hz) et le bouton RF PWR la puissance en W (étalonnage de 10 W à la puissance max, pleine échelle du bouton = puissance max). Quand la pleine déviation de l'échelle Po est inférieure à la puissance max, le bouton RF PWR prend cette valeur comme maximum (au-delà il reste au maximum). Width : 3 points seulement (200 Hz, 2400 Hz, 4000 Hz), les valeurs intermédiaires sont extrapolées et la largeur affichée ne dépasse jamais 4000 Hz. Le bouton CLAR se règle à la souris de 10 Hz en 10 Hz (3 pixels de glissement ou un cran de molette par pas). Le FT-2000 / FT-2000D a pour réglages d'origine l'étalonnage validé (vumètres, Po, RF PWR, Width). **Vue config** : le bloc LIAISON est masqué pour gagner de la place, et un bouton **Aligner** donne la même taille aux boutons (et aux potentiomètres) de même forme d'une section, de taille très proche (centre conservé, « Retour arrière » pour annuler). Le FT-2000 / FT-2000D a pour disposition d'origine celle validée sur le poste (boutons CLAR, NOTCH, CONT, DNF, DUAL, NAR, TUNER, VOX, MOX, potentiomètres du bas). **Réglage CONT** (FT-2000) : le bouton CONT affiche une fréquence en Hz (étalonnage en 3 points : 100 Hz tout à gauche, 2000 Hz au milieu, 4000 Hz tout à droite), dans la rubrique « Réglage Width / CONT / RF PWR ». **LOG** : 12 nouveaux thèmes d'affichage (n°28 à 40), bouton **QRZCQ** (ouvre la fiche du contact sur qrzcq.com, comme QRZ.com), boutons ronds − / + de zoom du texte, avec un réglage séparé pour la liste des contacts (tout à droite de la ligne des boutons), la réglette du cluster à droite et les trames du cluster en bas (après Cluster / Alerte). **LOG** : toutes les colonnes de la liste se redimensionnent à la souris (largeurs mémorisées), bouton **↔** après la flèche ▲ pour ajuster chaque colonne à son contenu, et les colonnes s'écartent avec le zoom du texte. Un bouton rond **↺** (réinit) à côté de − et + remet à 100 % le texte de toutes les zones du LOG. **Menu du FT-2000** : bouton MENU à droite de METER (même taille) ; fenêtre listant les menus 001 à 149 avec leur nom (manuel CAT) et leur valeur lue dans le poste (commande EX), modifiable (relecture de contrôle, confirmation pour les menus critiques), téléchargement des valeurs à la première connexion, clic droit pour modifier un nom ou définir les valeurs possibles. Dans la fenêtre Menu du FT-2000, les valeurs possibles de chacun des 149 menus viennent du manuel (colonne « Valeurs possibles ») ; pour un menu à liste, un clic sur la valeur ouvre la liste (FT-2000D : puissances 20/50/100/200 W) ; la signification de la valeur lue s'affiche, et le clic droit permet de corriger ou rétablir ces listes. La fenêtre Menu s'ouvre en 1366 x 700 (taille relevée sur la fenêtre de l'utilisateur), réduite si l'écran est plus petit. Un bandeau rouge d'avertissement en haut de la fenêtre Menu rappelle que chaque valeur modifiée est envoyée immédiatement au poste.

- **Journal (LOG) résident** : démarré avec le programme, fenêtre masquée ; la croix de la fenêtre la masque seulement, le bouton LOG la rouvre ; il reçoit toujours les QSO des logiciels (WSJT-X…) et le cluster tourne. Le programme se ferme avec la fenêtre de télécommande.
- **Boutons de fenêtre** (réduire / agrandir / fermer) qui disparaissaient en réduisant une fenêtre : cadre redessiné à chaque redimensionnement.
- **Export / import d'un seul poste** (⇅) : disposition, commandes et réglages d'affichage d'un poste, réimportables seuls ; le poste est reconnu automatiquement d'après le fichier, avec un avertissement qui nomme le poste écrasé.
- **Paramètres > Vumètres** : temps de maintien de la valeur maximale (0,5 s, puis 1 à 20 s) ; le repère et la valeur lue restent affichés ce temps-là.
- **Alerte ROS** (Paramètres ⚙ > Alerte ROS) : en émission, si le ROS lu sur le poste dépasse le seuil (3 par défaut, réglable) après un délai de 0 à 10 s (pas de 0,05 s), bips continus (2000 Hz, volume max, toutes les 0,25 s, réglables) jusqu'à l'arrêt par l'opérateur ; bandeau « ALERTE ROS » rouge clignotant sous le message d'état ; option : faire chuter la puissance à un % de la puissance réglée, avec bouton de test (TUNE 1500 Hz à la puissance de sécurité, en PTT ou en VOX). Le ROS est déduit de la lecture du poste (table du manuel Icom, approximative).
- **Message d'état** : renvoi à la ligne (plus caché par LIAISON) ; clic droit : ignorer l'avertissement « le poste répond un autre identifiant » ou les « ?; reçus » pour ce poste, les réafficher, copier. FT-2000D (ID 0252) accepté pour le FT-2000.
- **Vue config** (ex « config vue ») : avertissement à l'entrée ; clic droit : *Nom affiché* devient un menu déroulant de toutes les commandes (face avant + menus) qui remplit les champs ; S-mètre : échelle S et case agrandie.

## 1.1 — 2026-11-20

### Bouton TUNE
- **Bouton TUNE sur les 125 postes**, en bas à droite de la face avant (190 × 62, déplaçable en vue de configuration) : tonalité de 1500 Hz envoyée sur la carte son d'émission du poste (celle de « Micro vers le poste »), PTT par CAT ou VOX du poste, 5 à 60 s ; « ● TUNE » et compte à rebours pendant l'émission, second clic = arrêt (arrêt aussi si le poste est déconnecté).
- **Paramètres ⚙ > Bouton TUNE** : niveau (1 à 100 %), durée, case « VOX du poste », couleur au repos (vert) et pendant le TUNE (rouge), retour aux couleurs par défaut.

### Connexion
- Quand le poste ne répond plus (« Plus de réponse du poste »), le bouton passe à **CONNECTER** sur fond rouge ; un clic relance la connexion ; si le poste répond de nouveau, il redevient « DÉCONNECTER ».

### Vérification
- Autotest : 163 753 vérifications (bouton TUNE présent et dans la fenêtre pour chaque poste). Essayé en réel par l utilisateur : TUNE sur FT-2000, OK (autres postes non essayés).

## 1.0 — 2026-11-19 (première version publiée)

HamRadioLink 1.0 : télécommande de postes radio (face avant reproduite, pilotage CAT), serveur de commande IP, partage du poste, TCI, et **journal de trafic** intégré (bouton LOG).

### Postes et liaisons
- **125 postes** : Yaesu (36), Icom (55, CI-V), Kenwood (23), Elecraft (5), Xiegu (5) et « Poste commandé en TCI ». Face avant composée selon la famille du modèle ; pour les modèles dont le manuel CAT est analysé, les touches sont vérifiées contre le catalogue et retirées si absentes. FT-2000, FTdx10 et FTdx5000 (galvanomètre, afficheur VFD, trois afficheurs OLED) : faces avant complètes.
- **Yaesu à protocole binaire** : FT-817 / 818 / 857 / 897 (5 octets), et d'anciens modèles à bloc d'état (FT-847, FT-650, FT-100, FT-600, FT-747GX, FT-757GX, FT-767GX, FT-736R, FT-840 / 890 / 900 / 920, FT-990, FT-1000 / D / MP / Mark-V, d'après Hamlib, **sans manuel vérifié**).
- **Icom IC-7760** : même fenêtre que le projet IC7760Link (cascade, spectre, vumètres, CW / voix), réglages dans `data\ic7760.ini`.
- **Liaisons** qui transportent toutes les commandes du poste : port COM, CAT sur TCP, poste virtuel (simulateur strict), **TCI** (ExpertSDR3 / SunSDR, Thetis : VFO A / B, mode, PTT, TUNE, S-mètre, DRIVE, volume, MUTE, SPLIT, RIT).
- **Plusieurs postes connectés en même temps** (une coche par poste, deux icônes de scission, liaison propre à chaque poste, boutons de postes mémorisés, connexion automatique par clic droit sur CONNECTER). Bouton CONNECTER vert / rouge.
- Liste des postes triée par ordre alphabétique ; bouton **Ajouter** (nouveaux éléments à partir des catalogues des manuels) ; éditeur de commande par clic droit (config vue), moniteur CAT, poste virtuel.

### Partage et serveur
- **Partage du poste** (par poste) : port COM virtuel et / ou serveur TCP pour OmniRig, un logiciel de log, WSJT-X… ; installateur signé **com0com 3.0.0.0** embarqué, liste de toutes les paires avec leur état, création et suppression d'une paire.
- **Serveur de commande IP** (port 7809, second serveur possible) : WSJT-X, JTDX, JS8Call, SDRLink… pilotent le poste choisi, quel que soit son modèle. Noms de poste à espaces, liste des modes « Main Mode » / « Mode A », réglages protégés pour l'accès simultané, poste du serveur mémorisé, verrous et touche Lock = interface seulement.
- **Journal des commandes** : un fichier par jour (`logs\hamradiolink-AAAA-MM-JJ.log`), compact ou détaillé, purgé après 7 jours.

### Interface
- Titre « HamRadioLink 1.0 @F5PBG 2026 - poste ». Touche **PTT** verte / rouge avec **délai de sécurité TX** (clic droit). **Verrous** par clic droit (voile rouge réglable), touche **Lock**, vumètres barres ↔ aiguille, **Paramètres ⚙** (couleurs, molette, verrous, commande manuelle), **Export / import ⇅** (réglages, dispositions, réglages du poste).

### Export / import par parties et corrections des commandes
- **Export / import ⇅ par parties** pour tous les postes : logiciel et dispositions, réglages du poste, **menu interne du poste** (Yaesu FT-2000, FTdx5000, FT-450D, FT-950, FT-991A, FTdx3000) ; import sans redémarrage pour les réglages du poste. Fenêtre de l'**IC-7760** à jour de la version 2.9 d'IC7760Link (export du menu interne, mémoires, import à cases) et bouton **LOG** présent aussi sur ce poste.
- **Commandes contrôlées contre les manuels CAT officiels** : split du FT-2000 (FT2 / FT3), FT-450D, FT-950, FTdx3000, FTdx1200, FT-891, FT-991A, FT-710, FTdx101 (modes, AGC, split, mesures, délais, bornes, bandes) ; TS-480 / TS-590 / TS-890 / TS-2000 (AGC, FINE, RIT, bandes, échelles) ; Icom (ATT et préampli par modèle, MAIN = SUB en 07 B1, fréquences principale / secondaire en 25 00, DATA OFF en 1A06 00 00). Restent à refaire d'après leurs manuels : face avant du TS-990S, faces avant Elecraft K3 / K4, FTdx9000.

### Micro du PC vers le poste
- Clic droit sur la touche **PTT** (tous les postes qui en ont une) ou **Paramètres ⚙ > Micro vers le poste** (aussi pour les 19 anciens postes sans touche PTT) : le micro choisi est envoyé en continu sur la carte son d'émission du poste, en WASAPI partagé (les autres logiciels gardent le micro, rien n'est rejoué sur le PC). Réglage commun, mémorisé (`micro.*`).

### Journal de trafic (bouton LOG)
- Fenêtre à part : liste de QSO sans limite pratique, recherche, **Filtre** (indicatif, bande, mode, pays, dates, texte libre), colonnes au choix, onglets pour plusieurs journaux, import / export ADIF, doublons, statistiques, **Suivi des diplômes** (DXCC en couleurs, WAZ, WAC, WAS, IOTA).
- **Base MariaDB / MySQL au choix** (« Base… » avec tous les essais) ; MariaDB intégré installé automatiquement si aucun n'est présent ; **Importer / partager…** (retrouve le journal MariaDB d'un autre logiciel, copie ou partage direct, ou fichiers ADIF).
- **QSO de WSJT-X reçus automatiquement** (UDP 2333 « N1MM Logger+ », 2237 « Serveur UDP », 7825 ADIF brut, deux ports libres ; réglables dans Paramètres ⚙ et dans le journal).
- **Fenêtre Ajouter** : infos de l'indicatif 0,05 s après la frappe (nom, QTH, locator, commentaire du dernier contact), variantes /P /M /MM /QRP, « Recherche approfondie », double-clic sur un ancien contact pour le modifier (Mise à jour), boutons qrz.com / qrzcq, fréquence et mode du poste actuel.
- **Configuration** : Station (indicatif, prénom, locator : **distance calculée à la réception** ; Outils > Vérifier les distances pour les anciens), **DX Cluster**, Importer / partager, Sauvegarde ADIF, Base, Ports.
- **DX Cluster** : clusters enregistrés, connexion / reconnexion automatiques ; réglette à droite (échelle de la bande, indicatifs, curseurs VFO A / VFO B, zoom à la molette, clic sur un indicatif = le poste se règle et la fenêtre Ajouter reprend l'indicatif, filtres numérique / CW / phonie / FreeDV) ; trames en bas avec boutons Cluster et Alerte (bip sur un texte, lignes reliées par « ou » / « et »).
- **Envois en ligne** : QRZ.com, Club Log (jeton personnel), eQSL, LoTW (TQSL) ; **Envoyer à tous les logs en ligne** dans une fenêtre de progression non bloquante (annulable) ; colonnes « eQSL sent », « LOTW sent », « Club Log sent », « QRZ.com sent » (les deux dernières gardées dans un fichier à part) ; clic droit > Marquer envoyé / non envoyé, Exporter la sélection (ADIF) ou **pour LoTW (.tq8 signé par TQSL)** ; repli QRZ.com : fichier ADI + page d'import.
- **Thèmes** : 28 thèmes (de Windows 3.11 au plus moderne, mer, nature, rétro) appliqués à toutes les fenêtres du journal ; couleurs personnalisables (tablette de 64 couleurs + RVB), mémorisées par thème.
- **Télécommande prioritaire** : les traitements longs du journal (import, marquage, modification d'une colonne, distances, pays, signature LoTW) tournent sur un autre fil avec leur propre connexion, par petits paquets ; fermer la télécommande laisse le journal ouvert (postes déconnectés), relancer HamRadioLink la ramène (une seule copie du programme à la fois).
- Données dans `data\journal\` ; réglages `jn.*` dans `settings.ini`.

### Vérification
- **Autotest** : 159 229 vérifications (commandes de chaque poste contre un simulateur strict, partage, serveur, TCI sur un vrai WebSocket simulé, anciens Yaesu, verrous, journal, délai TX) ; essai du journal sur base isolée (34 contrôles : WSJT-X, ADIF, fenêtres, thèmes, envois simulés, traitements en arrière-plan).
- Essayé par l'auteur sur FT-2000 et FTdx10 réels, avec un vrai DX Cluster, de vrais contacts WSJT-X et un vrai journal. **Pas essayé en réel** : les envois vers QRZ.com, Club Log, eQSL et LoTW, les autres postes, un vrai serveur TCI, la création de paires com0com par le programme.



