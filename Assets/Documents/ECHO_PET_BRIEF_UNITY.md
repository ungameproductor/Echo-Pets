# Echo Pet — Brief per Unity

Documento di riferimento per riprodurre Echo Pet in Unity.

Descrizione delle **funzionalità principali** del gioco. Non è una specifica di architettura né di codice: Unity può scegliere scene, sistemi, data model, AI del pet, networking e bilanciamento.

Echo Pet è un **virtual pet cozy** in stile Tamagotchi moderno. Il giocatore adotta una creatura unica, se ne prende cura nel tempo, arreda la stanza, gioca a minigiochi e torna ogni giorno.

Tono: caldo, morbido, giocattoloso. Riferimenti visivi: Animal Crossing, interni Pokémon cozy, Tamagotchi, UI Nintendo casual.

---

## 1. Esperienza del giocatore

### Menu principale
- **Inizia**: nuova partita. Se esiste già un salvataggio, chiedere conferma (sovrascrive).
- **Carica**: riprende la partita salvata, con un pannello di riepilogo (ultima sessione, tempo di gioco, livello).
- **Esci**: conferma prima di chiudere.

### Nuova partita
1. Scelta uovo (carosello).
2. Schiusa.
3. Schermata di presentazione del pet (aspetto, rarità, statistiche iniziali).
4. Il giocatore conferma e entra nella stanza.

### Loop quotidiano
Il pet vive nella propria stanza. Le statistiche cambiano nel tempo (anche a gioco chiuso). Il giocatore nutre, pulisce, fa il bagno, fa dormire, gioca e cura. Guadagna monete, compra oggetti, arreda, fa minigiochi, riscuote premi giornalieri.

---

## 2. Schermate

| Schermata | Cosa fa il giocatore |
|-----------|----------------------|
| Home | Vede il pet nella stanza, cura, arreda |
| Inventario | Oggetti, equipaggiamento, decorazioni |
| Negozio | Compra con monete/gemme; sezione premium |
| Gioca | Lancia i minigiochi |
| Eventi | Premi giornalieri ed eventi stagionali |
| Traguardi | Achievement e progressi |
| Profilo | Nome, DNA, preferenze, equipaggiamento |
| Sociale | Cerca giocatori, scopre stanze, preferiti |
| Impostazioni | Audio, grafica, controlli, accessibilità, lingua |

HUD sempre visibile (almeno in Home): nome, rarità, stato del pet, barre stat, monete, gemme, ora e fase del giorno.

---

## 3. Il pet

Ogni pet è unico. Alla schiusa si genera un DNA visivo e di personalità.

### Specie
- Echo Pet (default)
- Fluffling (morbido, affettuoso)
- Sparkite (energico)
- Murkwing (notturno)

Ogni specie può influenzare il ritmo delle statistiche. I dettagli numerici sono liberi.

### Uova
Carosello di 5 uova tematiche. Il giocatore sceglie il tema; l’aspetto esatto resta una sorpresa.

| Tema | Promessa |
|------|----------|
| Fuoco | Energia e felicità |
| Pianta | Fame e igiene più lente a calare |
| Acqua | Equilibrio, igiene e gioco |
| Tuono | Felicità extra quando si gioca spesso |
| Aurora | Tratti carismatici, umore variabile |

### Rarità
Comune, Non comune, Raro, Epico, Leggendario.

Rarità più alta = più tratti visivi speciali, più mutazioni, più tratti di personalità.

### Aspetto (DNA visivo)
Combinazione casuale di:
- Forma del corpo, taglia, pattern
- Colore primario e secondario
- Occhi, orecchie, coda
- Tratti speciali (bagliore, ali, corna, aura, corona, ecc.) sbloccati in base alla rarità
- Mutazioni visive (albino, melanistico, gigante, miniatura, iridescente, cristallino, bioluminescente, ecc.)

### Personalità
Tratti che cambiano come il pet reagisce alle statistiche nel tempo, ad esempio: curioso, pigro, energico, goloso, schizzinoso, resiliente, giocoso, malinconico, assonnato, robusto.

### Profilo
- Nome modificabile (filtro parole non consentite)
- Età, generazione, rarità, umore, personalità
- Cibo preferito e attività preferita (nascosti all’inizio, scoperti usando oggetti)
- Livello di legame con il giocatore
- Equipaggiamento: 3 slot (testa, corpo, accessorio) con effetti passivi

Toccando il pet, mostra una breve battuta in base a umore e stato (fame, sonno, sporco, malato, felice, ecc.).

---

## 4. Cura

Azioni dalla Home:

| Azione | Idea |
|--------|------|
| Nutri | Aumenta fame e un po’ di felicità. Azione temporizzata. |
| Pulisci | Igiene e felicità, riduce noia. Istantanea. |
| Bagno | Grande recupero igiene. Azione temporizzata. |
| Dormi / Sveglia | Recupera energia. Toggle. Il giocatore può svegliare a mano. |
| Gioca | Riduce noia, aumenta felicità, costa energia. Bloccato di notte. |
| Cura | Recupera salute. |

Le azioni non sono sempre disponibili: dipendono dallo stato del pet (es. non si nutre mentre dorme; non si gioca se è sporco o malato). Mostrare un hint chiaro quando un’azione è bloccata.

Alcune azioni danno una piccola ricompensa in monete, con limite giornaliero.

Hover/focus sulle azioni: anteprima degli effetti sulle barre stat.

### Stati del pet
Il pet può essere in riposo, mangiare, giocare, fare il bagno, dormire, sporco, malato.

Alcuni stati partono da un’azione del giocatore. Altri scattano da soli (es. igiene bassa → sporco; salute bassa → malato; energia bassa o notte → sonno).

Unity decide transizioni, durate e priorità. L’importante è che gli stati siano visibili (animazione + indicatore HUD) e che blocchino le azioni incoerenti.

---

## 5. Statistiche

Tutte da 0 a 100, visibili come barre.

| Stat | Comportamento atteso |
|------|----------------------|
| Fame | Cala nel tempo. Il giocatore nutre. |
| Energia | Recupera da sola; recupera molto di più dormendo. Alcune azioni la consumano. |
| Felicità | Cala lentamente. Cura, gioco e preferenze la alzano. |
| Igiene | Cala nel tempo. Pulizia e bagno la alzano. |
| Noia | Sale nel tempo (valore alto = peggio). Gioco e giocattoli la abbassano. |
| Salute | Non cala se le altre stat stanno bene. Cala se una stat è in crisi. Se resta a 0 troppo a lungo, il pet muore. |

Soglie visive: critica / bassa / normale / alta.

Le statistiche continuano a cambiare anche a gioco chiuso (progressione offline), con un tetto massimo di ore simulate al rientro.

Livello pet da XP (cura, minigiochi, ricompense). Le soglie di livello sono libere.

---

## 6. Giorno e notte

Il ciclo segue l’orologio reale del dispositivo.

Fasi: alba, giorno, tramonto, notte.

Effetti attesi:
- Illuminazione della stanza che cambia
- Di notte non si può usare l’azione Gioca
- Di notte il pet tende ad addormentarsi, salvo sveglia manuale
- All’alba può svegliarsi da solo se ha abbastanza energia

---

## 7. Inventario e oggetti

Inventario a slot, con capacità massima.

Categorie:
- Consumabili (cibo, saponi, medicine, snack)
- Equipaggiamento
- Decorazioni (pavimento o parete)
- Materiali

Azioni:
- Usare un consumabile sul pet (o trascinarlo sulla Home)
- Equipaggiare / rimuovere
- Vendere
- Posizionare decorazioni in casa

Se un consumabile è il cibo o il giocattolo preferito (innato ma nascosto), il pet lo “scopre”: bonus extra, aumento del legame, toast di scoperta.

Se l’uso fallisce (azione non permessa), l’oggetto non si consuma.

---

## 8. Negozio ed economia

Due valute:
- **Monete**: valuta soft, si guadagna giocando
- **Gemme**: valuta premium, rara

Fonti di monete: cura, minigiochi, login, passivo/offline, achievement, eventi.
Fonti di gemme: eventi, streak, shop premium.

Il negozio ha categorie (tutto, consumabili, equip, decorazioni, materiali), anteprima oggetto, acquisto, limiti di acquisto.

Sezione premium:
- Pacchetti gemme
- Cosmetici
- Bundle
- DLC

Regole da rispettare come idea di design (i numeri sono liberi):
- Partenza con un po’ di monete e poche gemme
- Cap del portafoglio
- Cap giornaliero di guadagno
- Cooldown e limiti sulle ricompense ripetute
- Inventario pieno = non si può comprare / ricevere

---

## 9. Casa

La Home è una stanza 2D in cui vive il pet.

Modalità Decora:
- Trascina arredi dall’inventario alla stanza
- Pavimento e parete sono superfici diverse (oggetto sbagliato = non si posiziona)
- Sposta, ruota, raccogli (torna in inventario)
- Temi visivi di pavimento (legno, moquette, piastrelle, erba) e pareti (caldo, freddo, stelle, righe)

L’arredo è cosmestico: non deve necessariamente cambiare le statistiche.

---

## 10. Minigiochi

Schermata Gioca con tre giochi, difficoltà 1–5, countdown, punteggio, record personale, possibilità di abbandonare.

| Gioco | Gameplay |
|-------|----------|
| Reaction Time | Aspetta il segnale, tocca il più in fretta possibile. False start e timeout penalizzano. |
| Memory Match | Gira carte e trova le coppie. Meno errori = punteggio più alto. |
| Endless Runner | Salta ostacoli. La velocità sale con la difficoltà. |

Completare un minigioco:
- Monete e XP in base a punteggio e difficoltà
- Boost alle stat del pet (energia / noia / felicità)
- Bonus se è un nuovo record
- Ricompensa ridotta se non si supera la soglia

---

## 11. Eventi live

### Premio giornaliero
Tabella a 7 giorni (monete, a volte gemme e oggetti). Rispettare lo stato “già riscosso” / “più tardi oggi” tra una sessione e l’altra. Streak di login.

### Eventi stagionali
Eventi a calendario (primavera, estate, inverno) con:
- Offerte negozio a tempo
- Milestone (es. gioca N minigiochi, fai N cure, mantieni lo streak)
- Ricompense one-shot

---

## 12. Traguardi

Achievement interni, allineabili a Steam.

Esempi:
- Prima cura, primo gioco, prima pulizia, primo nome
- 50 / 200 azioni di cura
- Salute o felicità al massimo
- Streak login 3 / 7 / 30 giorni
- 1000 monete accumulate, primo acquisto, 10 acquisti
- Primo minigioco, 10 minigiochi, nuovo record
- Primo mobile, 5 mobili
- 7 premi giornalieri, prima milestone stagionale
- Pet raro (nascosto)

Alcuni sono progressivi (barra), alcuni nascosti.

---

## 13. Sociale

Non è un MMO. È visita e scoperta.

- Cerca giocatore per ID o nome
- Profilo pubblico: pet, rarità, generazione, colori, anteprima stanza, arredi, achievement in evidenza
- Preferiti
- Scopri stanza casuale (costa 1 gemma)
- Se offline: mostrare profili di esempio, senza bloccare l’UI

Il networking reale è opzionale. Unity decide mock, local co-op o backend.

---

## 14. Ciclo di vita

Fasi: vivo → in pericolo (salute a 0) → morto → scelta nuovo uovo → presentazione.

Se la salute resta a 0 per alcuni minuti, overlay di addio. Inventario, casa, economia e progressi restano. Si sceglie un nuovo uovo. La **generazione** aumenta.

---

## 15. Tutorial

Primo avvio guidato, riproducibile dalle impostazioni.

Passi:
1. Benvenuto
2. Presenta HUD e statistiche
3. Chiede di nutrire il pet
4. Porta all’inventario
5. Porta al negozio
6. Chiusura

Spotlight sugli elementi UI, poi modal di completamento.

---

## 16. Salvataggio

Un salvataggio principale per giocatore.

Deve persistere: pet (DNA, stat, XP, nome, equip, preferenze, legame), inventario, casa, economia, eventi, achievement, impostazioni, tutorial, generazione.

Comportamenti attesi:
- Salvataggio automatico dopo azioni importanti e a intervalli
- Salvataggio in uscita
- Backup rotanti e ripristino dalle impostazioni
- Recupero se la sessione precedente è crashata
- Progressione offline al rientro (con tetto)

---

## 17. Impostazioni

**Audio:** muto, volume generale, musica, effetti, tasto prova suono.

**Grafica:** qualità bassa/media/alta, limite FPS, particelle, ciclo giorno/notte, V-Sync.

**Controlli:** scorciatoie tastiera, conferma prima delle azioni, tieni premuto per agire, vibrazione.

**Accessibilità:** riduci animazioni, alto contrasto, testo grande, annunci screen reader, focus tastiera più visibile.

**Lingua:** inglese (US/UK), italiano, spagnolo, francese.

**Salvataggio:** elenco backup e ripristino.

---

## 18. Audio e feedback

Musica da stanza (calma in Home, più vivace nei minigiochi).

Effetti per: click UI, successo, errore, navigazione, nutrire, giocare, pulire, ricompensa, acquisto, inizio/fine/hit/miss minigioco.

Feedback visivo: particelle sulle interazioni, animazioni del pet per ogni stato, toast per ricompense e scoperte.

---

## 19. Piattaforma

Gioco desktop (Windows / macOS / Linux), pensato anche per Steam:
- Achievement
- Cloud save
- Overlay
- DLC e acquisti in-app (opzionali)

Unity può usare Unity IAP / Steamworks oppure stub in editor.

---

## 20. Direzione visiva

- Palette: pesca, salvia, cielo, lilla, menta, crema, marrone caldo
- Forme arrotondate, teste grandi, espressioni semplici
- UI a card morbide, pulsanti a pillola, ombre calde
- Il pet e la stanza devono restare leggibili sotto l’HUD
- Stile 2D (sprite / pixel art coerente). Non mescolare pixel e vettoriale nello stesso piano di gioco

---

## Cosa Unity può decidere liberamente

- Architettura (scene, prefab, ScriptableObject, ECS, ecc.)
- Come rappresentare stati, AI e animazioni del pet
- Numeri di bilanciamento, durate, probabilità, prezzi, cap
- Come generare visivamente il DNA (shader, parti, recolor)
- Come implementare salvataggio, social e Steam
- Layout UI e controlli (mouse, tastiera, gamepad, touch)

L’obiettivo è lo stesso gioco: un compagno virtuale unico da curare ogni giorno, con casa, economia, minigiochi ed eventi, in un’atmosfera cozy.
