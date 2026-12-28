using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace HamRadioLink
{
    // Ordres parlés (2.40) : les mots d'une langue autre que le français, et ses nombres. Le français garde ses propres mots dans VoiceOrders.
    // « | » sépare plusieurs façons de dire ; « * » marque la place du nom ou de la valeur (« turn * off », « schalte * aus »).
    public class VoicePack
    {
        public string Code;
        public string Show, Put, Up, Down, TurnOn, TurnOff, On, Off;      // demander, régler, augmenter, baisser, mettre en marche, arrêter ; marche, arrêt après le nom
        public string Mode, Go, Band, Freq, Higher, Lower, Place;         // devant un mode ; devant une bande ou un VFO ; « * mètres » ; devant une fréquence ; « monte de * » ; « aller sur * » (une touche, une fenêtre)
        public string Article, To, By, And = "", Minus;                   // articles permis devant un nom ; « à » ; « de » (baisse de 10) ; mot entre centaines et unités
        public string Yes, No, Repeat, Quiet, Help, Undo, Units, Also, Drop, Say; public string[] Asks, Modes, Guide;      // Units, Also : « nom français=façons de dire » ; Drop : petits mots sans importance ; Say : aide dite à voix haute
        public bool Wide;                                                 // langue parlée aussi en Amérique : limites de bandes les plus larges
        string[] ones, tens, hundred; string thousand, thousands, hundredWord;
        // mesures : unités des nombres et séparateurs de la fréquence, sous leur nom interne
        const string Basic = "réducteur de bruit=N R|D N R;anti parasites=N B;anti parasites 1=N B|N B 1;anti parasites 2=N B 2;notch automatique=D N F;mode F T 8=F T 8;";

        static readonly Dictionary<string, VoicePack> all = new Dictionary<string, VoicePack>();
        public static VoicePack Get(string code) { lock (all) { VoicePack p; if (!all.TryGetValue(code, out p)) { p = Make(code); p.Code = code; p.Ready(); all[code] = p; } return p; } }
        static VoicePack Make(string code) { switch (code) { case "de": return De(); case "es": return Es(); case "it": return It(); case "pt": return Pt(); } return En(); }

        // ------------------------------------------------------------ anglais
        static VoicePack En()
        {
            VoicePack p = new VoicePack(); p.Wide = true;
            p.Show = "what is *|what's *|give me *|tell me *|read *"; p.Put = "set *|put *|change *"; p.Up = "increase *|raise *|turn up *|turn * up"; p.Down = "decrease *|lower *|reduce *|turn down *|turn * down"; p.TurnOn = "turn on *|turn * on|switch on *|switch * on|enable *|activate *"; p.TurnOff = "turn off *|turn * off|switch off *|switch * off|disable *"; p.On = "on"; p.Off = "off";
            p.Mode = "mode *|* mode|set mode to *|switch to *|change to *"; p.Go = "go to *|switch to *|change to *|select *"; p.Band = "* meters|* meter|* meter band"; p.Freq = "frequency *|set frequency to *|go to *|tune to *"; p.Higher = "up *|go up *|move up *|* up|* higher"; p.Lower = "down *|go down *|move down *|* down|* lower";
            p.Place = "go to *|jump to *"; p.Article = "the|my"; p.To = "to"; p.By = "by"; p.And = "and"; p.Minus = "minus"; p.Yes = "yes|confirm"; p.No = "no"; p.Repeat = "repeat|say again"; p.Quiet = "silence|be quiet"; p.Help = "help"; p.Undo = "undo|cancel"; p.Drop = "the|my|by";
            p.Units = "watts=watts|watt;pour cent=percent;megahertz=megahertz;kilohertz=kilohertz;hertz=hertz;virgule=point|decimal;decibels=decibels|D B;millisecondes=milliseconds;mots par minute=words per minute|W P M";
            p.Asks = new string[] { "frequency|what frequency", "mode|what mode", "band|what band", "V F O", "S W R", "signal|S meter|signal strength", "full status|status|radio status", "time|what time is it" };
            p.Modes = new string[] { "U S B|upper sideband", "L S B|lower sideband", "S S B|phone", "C W|telegraphy", "A M", "F M", "R T T Y|teletype", "data|digital" };
            p.Also = Basic + "puissance=output power|R F power;gain micro=microphone gain;préampli=preamplifier;compresseur=speech processor|processor;largeur du filtre=width|bandwidth;double écoute=dual receive;verrouillage=dial lock;vitesse C W=keyer speed;notch manuel=notch;niveau du squelch=squelch;atténuateur=attenuation";
            p.ones = "zero,one,two,three,four,five,six,seven,eight,nine,ten,eleven,twelve,thirteen,fourteen,fifteen,sixteen,seventeen,eighteen,nineteen".Split(','); p.tens = ",,twenty,thirty,forty,fifty,sixty,seventy,eighty,ninety".Split(','); p.hundredWord = "hundred"; p.thousand = "one thousand|a thousand"; p.thousands = "thousand";
            p.Say = "Say the name of a setting to hear it: frequency, power, signal. Say its value to change it: 14 230, 20 meters, U S B mode, power 50 watts, increase the volume. Go to, and the name of a button, to get there. Undo, to go back. The full list is in the settings.";
            p.Guide = new string[] { "Ask", "Just say the name: frequency, mode, band, V F O, S W R, signal, time, status, or the name of a setting below.\r\n    “Power?”, “What is the signal?”, “Noise reduction?”", "The radio", "Connect a radio: the list will show its settings.",
                "Frequency", "“14 230”, “14 megahertz 230”, “7 oh 90”, “21 point 285”, “up 5 kilohertz”, “down 500 hertz”\r\n    Outside the amateur bands, say “megahertz” or “point”: “9 megahertz 420”.", "Band", "“40 meters”, “Go to 20 meters”: ", "Mode", "“U S B mode”, “Switch to C W”: ",
                "On, off", "“Compressor on”, “Turn off the compressor”:", "Choices", "“A G C slow”:", "Values", "“Power 50 watts”, “Volume 40”, “Increase the volume”, “Decrease the power by 10”:", "And also", "“Undo” (puts the previous value back), “Repeat”, “Silence”, “Help”", "or", "Go to a button or a window", "“Go to power”, “Go to settings”. The button is selected: + and − adjust it. A window opens. In the logbook and the other windows, their own buttons too, and the name alone is enough: “Delete”, “Add”." }; return p;
        }
        // ------------------------------------------------------------ allemand
        static VoicePack De()
        {
            VoicePack p = new VoicePack();
            p.Show = "wie ist *|was ist *|wie hoch ist *|sag mir *|nenne *|lies *"; p.Put = "stelle *|stell *|setze *"; p.Up = "erhöhe *|* erhöhen"; p.Down = "verringere *|senke *|reduziere *|* verringern|* senken"; p.TurnOn = "schalte * ein|schalte * an|* einschalten|aktiviere *"; p.TurnOff = "schalte * aus|* ausschalten|deaktiviere *"; p.On = "ein|an"; p.Off = "aus";
            p.Mode = "Betriebsart *|Modus *|schalte auf *|wechsle zu *|wechsle auf *"; p.Go = "gehe auf *|geh auf *|wechsle auf *|schalte auf *|auf *"; p.Band = "* Meter|* Meter Band"; p.Freq = "Frequenz *|Frequenz auf *|gehe auf *|geh auf *"; p.Higher = "hoch um *|rauf um *|* höher|* hoch|* rauf"; p.Lower = "runter um *|* tiefer|* runter";
            p.Place = "gehe zu *|geh zu *|gehe zur *|gehe zum *|gehe auf *|geh auf *"; p.Article = "den|die|das"; p.To = "auf"; p.By = "um"; p.Minus = "minus"; p.Yes = "ja|bestätigen"; p.No = "nein"; p.Repeat = "wiederholen|noch einmal"; p.Quiet = "Ruhe|sei still"; p.Help = "Hilfe"; p.Undo = "rückgängig|zurücknehmen"; p.Drop = "den|die|das|der|um|mir";
            p.Units = "watts=Watt;pour cent=Prozent;megahertz=Megahertz;kilohertz=Kilohertz;hertz=Hertz;virgule=Komma|Punkt;decibels=Dezibel;millisecondes=Millisekunden;mots par minute=Wörter pro Minute";
            p.Asks = new string[] { "Frequenz|welche Frequenz", "Betriebsart|Modus|welche Betriebsart", "Band|welches Band", "V F O", "S W R|Stehwelle", "Signal|S Meter|Signalstärke", "vollständiger Status|Status", "Uhrzeit|wie spät ist es" };
            p.Modes = new string[] { "U S B|oberes Seitenband", "L S B|unteres Seitenband", "S S B|Phonie", "C W|Telegrafie", "A M", "F M", "R T T Y|Funkfernschreiben", "Daten|digital" };
            p.Also = Basic + "puissance=Sendeleistung;gain micro=Mikrofonpegel;préampli=Preamp;compresseur=Sprachprozessor;largeur du filtre=Bandbreite;anti parasites=N B|Noise Blanker;réducteur de bruit=N R|D N R|Noise Reduction;notch manuel=Notch;niveau du squelch=Rauschsperre|Squelch;squelch=Squelch;verrouillage=Verriegelung;vitesse C W=Geschwindigkeit";
            p.ones = "null,eins,zwei,drei,vier,fünf,sechs,sieben,acht,neun,zehn,elf,zwölf,dreizehn,vierzehn,fünfzehn,sechzehn,siebzehn,achtzehn,neunzehn".Split(','); p.tens = ",,zwanzig,dreißig,vierzig,fünfzig,sechzig,siebzig,achtzig,neunzig".Split(','); p.hundredWord = "hundert"; p.thousand = "tausend|ein tausend"; p.thousands = "tausend";
            p.Say = "Sagen Sie den Namen einer Einstellung, um sie zu hören: Frequenz, Leistung, Signal. Sagen Sie ihren Wert, um sie zu ändern: 14 230, 20 Meter, Betriebsart U S B, Leistung 50 Watt, erhöhe die Lautstärke. Gehe zu, und der Name einer Taste, um dorthin zu gelangen. Rückgängig, um zurückzugehen. Die vollständige Liste steht in den Einstellungen.";
            p.Guide = new string[] { "Fragen", "Sagen Sie nur den Namen: Frequenz, Betriebsart, Band, V F O, S W R, Signal, Uhrzeit, Status oder den Namen einer Einstellung unten.\r\n    „Leistung?“, „Wie ist das Signal?“, „Rauschunterdrückung?“", "Das Funkgerät", "Verbinden Sie ein Funkgerät: die Liste zeigt dann seine Einstellungen.",
                "Frequenz", "„14 230“, „14 Megahertz 230“, „7 null 90“, „21 Komma 285“, „hoch um 5 Kilohertz“, „runter um 500 Hertz“\r\n    Außerhalb der Amateurbänder sagen Sie „Megahertz“ oder „Komma“: „9 Megahertz 420“.", "Band", "„40 Meter“, „Gehe auf 20 Meter“: ", "Betriebsart", "„Betriebsart U S B“, „Schalte auf C W“: ",
                "Ein, aus", "„Kompressor ein“, „Schalte den Kompressor aus“:", "Auswahl", "„A G C langsam“:", "Werte", "„Leistung 50 Watt“, „Lautstärke 40“, „Erhöhe die Lautstärke“, „Verringere die Leistung um 10“:", "Außerdem", "„Rückgängig“ (stellt den vorigen Wert wieder her), „Wiederholen“, „Ruhe“, „Hilfe“", "oder", "Zu einer Taste oder einem Fenster gehen", "„Gehe zu Leistung“, „Gehe zu Einstellungen“. Die Taste ist gewählt: + und − stellen sie ein. Ein Fenster öffnet sich. Im Logbuch und in den anderen Fenstern auch deren eigene Tasten, und der Name allein genügt: „Löschen“, „Hinzufügen“." }; return p;
        }
        // ------------------------------------------------------------ espagnol
        static VoicePack Es()
        {
            VoicePack p = new VoicePack(); p.Wide = true;
            p.Show = "dime *|dame *|cuál es *|lee *"; p.Put = "pon *|ajusta *|fija *"; p.Up = "aumenta *|sube *"; p.Down = "baja *|reduce *|disminuye *"; p.TurnOn = "activa *|enciende *|conecta *"; p.TurnOff = "desactiva *|apaga *|quita *"; p.On = "activado|activada|encendido|encendida"; p.Off = "desactivado|desactivada|apagado|apagada";
            p.Mode = "modo *|pasa a *|cambia a *|pasa a modo *"; p.Go = "pasa a *|ve a *|cambia a *"; p.Band = "* metros|banda de * metros"; p.Freq = "frecuencia *|frecuencia a *|ve a *|sintoniza *"; p.Higher = "sube *|* arriba"; p.Lower = "baja *|* abajo";
            p.Place = "ve a *|ve al *|ir a *|ir al *"; p.Article = "el|la"; p.To = "a"; p.By = "en"; p.Minus = "menos"; p.Yes = "sí|confirma"; p.No = "no"; p.Repeat = "repite|repetir"; p.Quiet = "silencio|cállate"; p.Help = "ayuda"; p.Undo = "anula|deshacer|cancela"; p.Drop = "el|la|los|las|en|de|del";
            p.Units = "watts=vatios|vatio|watts;pour cent=por ciento;megahertz=megahercios|megahertz;kilohertz=kilohercios|kilohertz;hertz=hercios|hertz;virgule=coma|punto;decibels=decibelios;millisecondes=milisegundos;mots par minute=palabras por minuto";
            p.Asks = new string[] { "frecuencia|qué frecuencia", "modo|qué modo", "banda|qué banda", "V F O", "R O E|estacionarias", "señal|nivel de señal", "estado completo|estado", "hora|qué hora es" };
            p.Modes = new string[] { "U S B|banda lateral superior", "L S B|banda lateral inferior", "S S B|fonía", "C W|telegrafía", "A M", "F M", "R T T Y|teletipo", "datos|digital" };
            p.Also = Basic + "préampli=previo;compresseur=procesador;largeur du filtre=ancho|ancho de banda;anti parasites=N B|noise blanker;réducteur de bruit=N R|D N R|reducción de ruido;notch manuel=notch;niveau du squelch=silenciador|squelch;squelch=squelch;vitesse C W=velocidad";
            p.ones = "cero,uno,dos,tres,cuatro,cinco,seis,siete,ocho,nueve,diez,once,doce,trece,catorce,quince,dieciséis,diecisiete,dieciocho,diecinueve".Split(','); p.tens = ",,veinte,treinta,cuarenta,cincuenta,sesenta,setenta,ochenta,noventa".Split(','); p.hundred = "cien,ciento,doscientos,trescientos,cuatrocientos,quinientos,seiscientos,setecientos,ochocientos,novecientos".Split(','); p.thousand = p.thousands = "mil";
            p.Say = "Diga el nombre de un ajuste para oírlo: frecuencia, potencia, señal. Diga su valor para cambiarlo: 14 230, 20 metros, modo U S B, potencia 50 vatios, aumenta el volumen. Ve a, y el nombre de un botón, para ir allí. Anula, para volver atrás. La lista completa está en los ajustes.";
            p.Guide = new string[] { "Preguntar", "Diga solo el nombre: frecuencia, modo, banda, V F O, R O E, señal, hora, estado, o el nombre de un ajuste de abajo.\r\n    «¿Potencia?», «Dime la señal», «¿Reductor de ruido?»", "El equipo", "Conecte un equipo: la lista mostrará sus ajustes.",
                "Frecuencia", "«14 230», «14 megahercios 230», «7 cero 90», «21 punto 285», «sube 5 kilohercios», «baja 500 hercios»\r\n    Fuera de las bandas de aficionados, diga «megahercios» o «punto»: «9 megahercios 420».", "Banda", "«40 metros», «Pasa a 20 metros»: ", "Modo", "«Modo U S B», «Pasa a C W»: ",
                "Activar, desactivar", "«Compresor activado», «Desactiva el compresor»:", "Opciones", "«A G C lento»:", "Valores", "«Potencia 50 vatios», «Volumen 40», «Aumenta el volumen», «Baja la potencia en 10»:", "Y también", "«Anula» (vuelve al valor anterior), «Repite», «Silencio», «Ayuda»", "o", "Ir a un botón o a una ventana", "«Ve a potencia», «Ve a ajustes». El botón queda elegido: + y − lo ajustan. Una ventana se abre. En el libro de guardia y en las demás ventanas, también sus propios botones, y basta con el nombre: «Eliminar», «Añadir»." }; return p;
        }
        // ------------------------------------------------------------ italien
        static VoicePack It()
        {
            VoicePack p = new VoicePack();
            p.Show = "dimmi *|dammi *|qual è *|leggi *"; p.Put = "imposta *|metti *|regola *"; p.Up = "aumenta *|alza *"; p.Down = "abbassa *|riduci *|diminuisci *"; p.TurnOn = "attiva *|accendi *|inserisci *"; p.TurnOff = "disattiva *|spegni *|togli *"; p.On = "acceso|accesa|attivo"; p.Off = "spento|spenta|disattivato";
            p.Mode = "modo *|passa a *|passa in *"; p.Go = "passa a *|passa ai *|vai a *|vai ai *"; p.Band = "* metri|banda dei * metri"; p.Freq = "frequenza *|frequenza a *|vai a *|sintonizza *"; p.Higher = "sali di *|su di *|* più su"; p.Lower = "scendi di *|giù di *|* più giù";
            p.Place = "vai a *|vai al *|vai alla *|vai ai *|vai alle *|vai su *|vai sul *|vai sulla *"; p.Article = "il|lo|la"; p.To = "a"; p.By = "di"; p.Minus = "meno"; p.Yes = "sì|conferma"; p.No = "no"; p.Repeat = "ripeti"; p.Quiet = "silenzio"; p.Help = "aiuto"; p.Undo = "annulla"; p.Drop = "il|lo|la|l|i|gli|le|di|del|dello|della|dell|dei|d";
            p.Units = "watts=watt;pour cent=per cento;megahertz=megahertz;kilohertz=kilohertz;hertz=hertz;virgule=virgola|punto;decibels=decibel;millisecondes=millisecondi;mots par minute=parole al minuto";
            p.Asks = new string[] { "frequenza|che frequenza", "modo|che modo", "banda|che banda", "V F O", "R O S|onde stazionarie", "segnale|livello del segnale", "stato completo|stato", "ora|che ora è|che ore sono" };
            p.Modes = new string[] { "U S B|banda laterale superiore", "L S B|banda laterale inferiore", "S S B|fonia", "C W|telegrafia", "A M", "F M", "R T T Y|telescrivente", "dati|digitale" };
            p.Also = Basic + "compresseur=processore;largeur du filtre=larghezza;anti parasites=N B|noise blanker;réducteur de bruit=N R|D N R|riduzione del rumore;notch manuel=notch;niveau du squelch=squelch;vitesse C W=velocità";
            p.ones = "zero,uno,due,tre,quattro,cinque,sei,sette,otto,nove,dieci,undici,dodici,tredici,quattordici,quindici,sedici,diciassette,diciotto,diciannove".Split(','); p.tens = ",,venti,trenta,quaranta,cinquanta,sessanta,settanta,ottanta,novanta".Split(','); p.hundredWord = "cento"; p.thousand = "mille"; p.thousands = "mila";
            p.Say = "Dica il nome di una regolazione per sentirla: frequenza, potenza, segnale. Dica il suo valore per cambiarla: 14 230, 20 metri, modo U S B, potenza 50 watt, aumenta il volume. Vai a, e il nome di un pulsante, per raggiungerlo. Annulla, per tornare indietro. L'elenco completo è nelle impostazioni.";
            p.Guide = new string[] { "Chiedere", "Dica solo il nome: frequenza, modo, banda, V F O, R O S, segnale, ora, stato, o il nome di una regolazione qui sotto.\r\n    «Potenza?», «Dimmi il segnale», «Riduttore di rumore?»", "La radio", "Colleghi una radio: l'elenco mostrerà le sue regolazioni.",
                "Frequenza", "«14 230», «14 megahertz 230», «7 zero 90», «21 virgola 285», «sali di 5 kilohertz», «scendi di 500 hertz»\r\n    Fuori dalle bande amatoriali, dica «megahertz» o «virgola»: «9 megahertz 420».", "Banda", "«40 metri», «Passa ai 20 metri»: ", "Modo", "«Modo U S B», «Passa a C W»: ",
                "Accendere, spegnere", "«Compressore acceso», «Disattiva il compressore»:", "Scelte", "«A G C lento»:", "Valori", "«Potenza 50 watt», «Volume 40», «Aumenta il volume», «Abbassa la potenza di 10»:", "E anche", "«Annulla» (rimette il valore di prima), «Ripeti», «Silenzio», «Aiuto»", "o", "Andare a un pulsante o a una finestra", "«Vai a potenza», «Vai a impostazioni». Il pulsante è scelto: + e − lo regolano. Una finestra si apre. Nel quaderno di stazione e nelle altre finestre, anche i loro pulsanti, e basta il nome: «Elimina», «Aggiungi»." }; return p;
        }
        // ------------------------------------------------------------ portugais du Brésil (le seul que Windows sache écouter)
        static VoicePack Pt()
        {
            VoicePack p = new VoicePack(); p.Wide = true;
            p.Show = "diga *|me diga *|qual é *|leia *"; p.Put = "ajuste *|ajusta *|coloque *"; p.Up = "aumente *|aumenta *"; p.Down = "abaixe *|abaixa *|diminua *|reduza *"; p.TurnOn = "ligue *|liga *|ative *|ativa *"; p.TurnOff = "desligue *|desliga *|desative *|desativa *"; p.On = "ligado|ligada|ativado"; p.Off = "desligado|desligada|desativado";
            p.Mode = "modo *|passe para *|mude para *"; p.Go = "passe para *|mude para *|vá para *"; p.Band = "* metros|faixa de * metros|banda de * metros"; p.Freq = "frequência *|frequência para *|vá para *|sintonize *"; p.Higher = "suba *|sobe *|* acima"; p.Lower = "desça *|desce *|* abaixo";
            p.Place = "vá para *|ir para *|vá em *"; p.Article = "o|a"; p.To = "para"; p.By = "em"; p.And = "e"; p.Minus = "menos"; p.Yes = "sim|confirma"; p.No = "não"; p.Repeat = "repita|repetir"; p.Quiet = "silêncio"; p.Help = "ajuda"; p.Undo = "desfaça|desfazer|cancele"; p.Drop = "o|a|os|as|do|da|de|em|me";
            p.Units = "watts=watts|watt;pour cent=por cento;megahertz=megahertz;kilohertz=quilohertz|kilohertz;hertz=hertz;virgule=vírgula|ponto;decibels=decibéis;millisecondes=milissegundos;mots par minute=palavras por minuto";
            p.Asks = new string[] { "frequência|qual frequência", "modo|qual modo", "faixa|banda|qual faixa", "V F O", "R O E|estacionárias", "sinal|nível do sinal", "estado completo|estado", "hora|que horas são" };
            p.Modes = new string[] { "U S B|banda lateral superior", "L S B|banda lateral inferior", "S S B|fonia", "C W|telegrafia", "A M", "F M", "R T T Y|teletipo", "dados|digital" };
            p.Also = Basic + "compresseur=processador;largeur du filtre=largura;anti parasites=N B|noise blanker;réducteur de bruit=N R|D N R|redução de ruído;notch manuel=notch;niveau du squelch=silenciador|squelch;squelch=squelch;vitesse C W=velocidade";
            p.ones = "zero,um,dois,três,quatro,cinco,seis,sete,oito,nove,dez,onze,doze,treze,quatorze,quinze,dezesseis,dezessete,dezoito,dezenove".Split(','); p.tens = ",,vinte,trinta,quarenta,cinquenta,sessenta,setenta,oitenta,noventa".Split(','); p.hundred = "cem,cento,duzentos,trezentos,quatrocentos,quinhentos,seiscentos,setecentos,oitocentos,novecentos".Split(','); p.thousand = p.thousands = "mil";
            p.Say = "Diga o nome de um ajuste para ouvi-lo: frequência, potência, sinal. Diga o valor para mudá-lo: 14 230, 20 metros, modo U S B, potência 50 watts, aumente o volume. Vá para, e o nome de um botão, para chegar lá. Desfaça, para voltar atrás. A lista completa está nas configurações.";
            p.Guide = new string[] { "Perguntar", "Diga só o nome: frequência, modo, faixa, V F O, R O E, sinal, hora, estado, ou o nome de um ajuste abaixo.\r\n    “Potência?”, “Diga o sinal”, “Redutor de ruído?”", "O rádio", "Conecte um rádio: a lista mostrará os seus ajustes.",
                "Frequência", "“14 230”, “14 megahertz 230”, “7 zero 90”, “21 ponto 285”, “suba 5 quilohertz”, “desça 500 hertz”\r\n    Fora das faixas de radioamador, diga “megahertz” ou “ponto”: “9 megahertz 420”.", "Faixa", "“40 metros”, “Passe para 20 metros”: ", "Modo", "“Modo U S B”, “Passe para C W”: ",
                "Ligar, desligar", "“Compressor ligado”, “Desligue o compressor”:", "Opções", "“A G C lento”:", "Valores", "“Potência 50 watts”, “Volume 40”, “Aumente o volume”, “Abaixe a potência em 10”:", "E também", "“Desfaça” (volta ao valor anterior), “Repita”, “Silêncio”, “Ajuda”", "ou", "Ir para um botão ou uma janela", "“Vá para potência”, “Vá para configurações”. O botão fica escolhido: + e − o ajustam. Uma janela se abre. No livro de registro e nas outras janelas, também os botões delas, e basta o nome: “Eliminar”, “Adicionar”." }; return p;
        }

        // ------------------------------------------------------------ nombres : nombre -> mots
        // façons de dire un nombre de 0 à 99, la plus courante d'abord
        public List<string> Low(int n)
        {
            List<string> r = new List<string>(); int d = n / 10, u = n % 10; if (n < 20) r.Add(ones[n]);
            else if (u == 0) r.Add(tens[d]);
            else switch (Code)
            {
                case "de": r.Add((u == 1 ? "ein" : ones[u]) + "und" + tens[d]); break;
                case "es": if (d == 2) r.Add("veinti" + (u == 2 ? "dós" : u == 3 ? "trés" : u == 6 ? "séis" : ones[u])); else r.Add(tens[d] + " y " + ones[u]); if (u == 1) r.Add(d == 2 ? "veintiún" : tens[d] + " y un"); break;
                case "it": r.Add((u == 1 || u == 8 ? tens[d].Substring(0, tens[d].Length - 1) : tens[d]) + (u == 3 ? "tré" : ones[u])); break;
                case "pt": r.Add(tens[d] + " e " + ones[u]); break;
                default: r.Add(tens[d] + " " + ones[u]); break;
            }
            string more = Code == "en" ? (n == 0 ? "oh" : "") : Code == "de" ? (n == 1 ? "ein" : n == 2 ? "zwo" : "") : Code == "es" || Code == "it" ? (n == 1 ? "un" : "") : n == 1 ? "uma" : n == 2 ? "duas" : n == 6 ? "meia" : n == 14 ? "catorze" : ""; if (more.Length > 0) r.Add(more); return r;
        }
        // k centaines : seules (« cien », « cem »), ou suivies de quelque chose (« ciento », « cento »)
        public string Hundreds(int k, bool alone) { if (hundred != null) return k == 1 ? hundred[alone ? 0 : 1] : hundred[k]; return k == 1 ? (Code == "it" ? hundredWord : Code == "de" ? "hundert|ein hundert" : "one hundred|a hundred|hundred") : ones[k] + " " + hundredWord; }
        public string OneThousand { get { return thousand; } } public string Thousands { get { return thousands; } } public string HundredWord { get { return hundredWord; } }
        static string First(string list) { int i = list.IndexOf('|'); return i < 0 ? list : list.Substring(0, i); }
        // nombre de 0 à 9999, la façon la plus courante
        public string Spell(int n)
        {
            if (n < 100) return Low(n)[0]; string link = And.Length > 0 && Code == "pt" ? " " + And + " " : " "; if (n < 1000) return First(Hundreds(n / 100, n % 100 == 0)) + (n % 100 == 0 ? "" : link + Low(n % 100)[0]);
            return (n < 2000 ? First(thousand) : ones[n / 1000] + " " + thousands) + (n % 1000 == 0 ? "" : " " + Spell(n % 1000));
        }
        public string SpellAll(string s) { return Regex.Replace(s, @"\d+", delegate(Match m) { int n; return int.TryParse(m.Value, out n) && n < 10000 ? Spell(n) : m.Value; }); }

        // ------------------------------------------------------------ texte reconnu -> mots simples : minuscules sans accents, petits mots retirés, sigles recollés (« U S B » = « usb »), unités sous leur nom interne, « à » = « @ »
        HashSet<string> drop, to; List<KeyValuePair<string, string>> units; Dictionary<string, int> low, high;
        static string Bare(string w) { StringBuilder b = new StringBuilder(); foreach (char c in w.ToLowerInvariant().Replace("ß", "ss").Normalize(NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c)) b.Append(c); return b.ToString(); }
        public string Fold(string s)
        {
            StringBuilder b = new StringBuilder(" "); bool prev = false;
            foreach (string w in (s ?? "").Replace('’', ' ').Replace('\'', ' ').Replace('-', ' ').Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                bool one = w.Length == 1 && char.IsUpper(w[0]); string k = Bare(w); if (k.Length == 0) continue; if (!one && to.Contains(k)) { b.Append("@ "); prev = false; continue; } if (!one && drop.Contains(k)) { prev = false; continue; }      // « A » d'un sigle, mais « a » petit mot
                if (hundredWord != null && Code != "en" && k.Length > hundredWord.Length) k = k.Replace(hundredWord, " " + hundredWord + " ").Trim(); if (one && prev) b.Length--; b.Append(k).Append(' '); prev = one;
            }
            string t = b.ToString(); if (units != null) foreach (KeyValuePair<string, string> u in units) t = t.Replace(u.Key, u.Value); return t.Trim();
        }
        void Ready()
        {
            drop = new HashSet<string>(Array.ConvertAll(Drop.Split('|'), Bare)); to = new HashSet<string>(Array.ConvertAll(To.Split('|'), Bare)); List<KeyValuePair<string, string>> l = new List<KeyValuePair<string, string>>();
            foreach (string p in Units.Split(';')) { int i = p.IndexOf('='); foreach (string s in p.Substring(i + 1).Split('|')) l.Add(new KeyValuePair<string, string>(" " + Fold(s) + " ", " " + p.Substring(0, i) + " ")); } l.Sort(delegate(KeyValuePair<string, string> a, KeyValuePair<string, string> z) { return z.Key.Length.CompareTo(a.Key.Length); });
            low = new Dictionary<string, int>(); for (int n = 0; n < 100; n++) foreach (string s in Low(n)) low[Fold(s)] = n; high = new Dictionary<string, int>(); if (hundred != null) for (int k = 0; k < 10; k++) high[Fold(hundred[k])] = Math.Max(1, k); units = l;
        }
        // une liste de mots ou de tournures, simplifiés une seule fois ; la plus longue d'abord
        readonly Dictionary<string, string[]> keys = new Dictionary<string, string[]>();
        string[] Keys(string list)
        {
            lock (keys) { string[] k; if (keys.TryGetValue(list, out k)) return k; List<string> l = new List<string>(); foreach (string s in list.Split('|')) { int i = s.IndexOf('*'); l.Add(i < 0 ? Fold(s) : Fold(s.Substring(0, i)) + "*" + Fold(s.Substring(i + 1))); } l.Sort(delegate(string a, string z) { return z.Length.CompareTo(a.Length); }); return keys[list] = l.ToArray(); }
        }
        public bool Is(string t, string list) { return Array.IndexOf(Keys(list), t) >= 0; }
        // la phrase suit-elle une de ces tournures ? t devient ce qui est à la place de « * »
        public bool Fit(ref string t, string list)
        {
            foreach (string k in Keys(list))
            {
                int i = k.IndexOf('*'); string a = k.Substring(0, i), z = k.Substring(i + 1), x = t; if (a.Length > 0) { if (!x.StartsWith(a + " ", StringComparison.Ordinal)) continue; x = x.Substring(a.Length + 1); } if (z.Length > 0) { if (!x.EndsWith(" " + z, StringComparison.Ordinal)) continue; x = x.Substring(0, x.Length - z.Length - 1); }
                if (x.Length > 0) { t = x; return true; }
            }
            return false;
        }

        // ------------------------------------------------------------ mots -> nombre. Les mots a à z (exclu) forment-ils exactement un nombre ? Rend -1 si non
        int Two(List<string> m, int a, int z) { int v; return z > a && z - a < 4 && low.TryGetValue(string.Join(" ", m.GetRange(a, z - a).ToArray()), out v) ? v : -1; }
        int Skip(List<string> m, int i, int z) { return And.Length > 0 && i < z - 1 && m[i] == And ? i + 1 : i; }
        public int Num(List<string> m, int a, int z)
        {
            if (z <= a) return -1; int v; if (z - a == 1 && m[a].Length < 6 && int.TryParse(m[a], out v)) return v;
            for (int i = a; i < z; i++) if (m[i] == thousands || (m[i] == thousand && i == a)) { int g = i == a || (i == a + 1 && m[a] == "a") ? 1 : Num(m, a, i), r = i + 1 == z ? 0 : Num(m, Skip(m, i + 1, z), z); return g < 1 || g > 999 || r < 0 || r > 999 || (i + 1 < z && r == 0) ? -1 : g * 1000 + r; }
            if (hundred != null) { int h; if (!high.TryGetValue(m[a], out h)) return Two(m, a, z); int r = a + 1 == z ? 0 : Two(m, Skip(m, a + 1, z), z); return r < 0 || (a + 1 < z && r == 0) ? -1 : h * 100 + r; }
            for (int i = a; i < z; i++) if (m[i] == hundredWord) { int g = i == a || (i == a + 1 && m[a] == "a") ? 1 : Two(m, a, i), r = i + 1 == z ? 0 : Two(m, Skip(m, i + 1, z), z); return g < 1 || (g > 9 && (Code != "en" || g % 10 == 0)) || r < 0 || (i + 1 < z && r == 0) ? -1 : g * 100 + r; }      // « twenty four hundred » = 2400
            return Two(m, a, z);
        }
        // nombre de mégahertz ou de mètres : en anglais, « one forty four » = 144, « four thirty two » = 432, « one sixty » = 160
        public int Mega(List<string> m, int a, int z) { int v = Num(m, a, z); if (v >= 0 || Code != "en" || z - a < 2) return v; int h = Two(m, a, a + 1), r = Two(m, a + 1, z); return h > 0 && h < 10 && r > 9 ? h * 100 + r : -1; }
        public List<string> MegaWays(int n) { if (n < 100) return Low(n); List<string> r = new List<string>(); foreach (string h in Hundreds(n / 100, n % 100 == 0).Split('|')) r.Add(h + (n % 100 == 0 ? "" : (Code == "pt" ? " e " : " ") + Low(n % 100)[0])); if (Code == "en" && n % 100 > 9) r.Add(ones[n / 100] + " " + Low(n % 100)[0]); return r; }
    }
}
