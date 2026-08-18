using System.Collections.Generic;

namespace EchoPets.Settings
{
    public enum GameLanguage
    {
        English,
        Italian,
        Spanish,
        French
    }

    /// <summary>
    /// EN / IT / ES / FR string table for UI chrome.
    /// </summary>
    public static class Localization
    {
        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>();
        private static GameLanguage _language = GameLanguage.English;

        public static GameLanguage Language => _language;

        static Localization()
        {
            Add("ui.close", "Close", "Chiudi", "Cerrar", "Fermer");
            Add("ui.confirm", "Confirm", "Conferma", "Confirmar", "Confirmer");
            Add("ui.cancel", "Cancel", "Annulla", "Cancelar", "Annuler");
            Add("ui.save", "Save", "Salva", "Guardar", "Enregistrer");
            Add("ui.yes", "Yes", "Sì", "Sí", "Oui");
            Add("settings.on", "On", "Sì", "Sí", "Oui");
            Add("settings.off", "Off", "No", "No", "Non");
            Add("ui.hold", "Hold to act", "Tieni premuto", "Mantén pulsado", "Maintenir");

            Add("window.MainMenu", "Echo Pets", "Echo Pets", "Echo Pets", "Echo Pets");
            Add("window.EggCarousel", "Choose an Egg", "Scegli un uovo", "Elige un huevo", "Choisis un œuf");
            Add("window.EggReveal", "Your pet hatched!", "Il tuo pet è nato!", "¡Tu mascota nació!", "Ton compagnon est né !");
            Add("window.Inventory", "Inventory", "Inventario", "Inventario", "Inventaire");
            Add("window.Shop", "Shop", "Negozio", "Tienda", "Boutique");
            Add("window.MinigameHub", "Play", "Gioca", "Jugar", "Jouer");
            Add("window.Events", "Events", "Eventi", "Eventos", "Événements");
            Add("window.Achievements", "Achievements", "Traguardi", "Logros", "Succès");
            Add("window.Profile", "Profile", "Profilo", "Perfil", "Profil");
            Add("window.Social", "Friends", "Amici", "Amigos", "Amis");
            Add("window.Settings", "Settings", "Impostazioni", "Ajustes", "Réglages");
            Add("window.Goodbye", "Goodbye", "Addio", "Adiós", "Adieu");

            Add("menu.tagline", "A cozy pet to care for, even when you're away.", "Un pet accogliente da accudire, anche quando non ci sei.", "Una mascota cálida para cuidar, incluso cuando no estás.", "Un compagnon doux à choyer, même en ton absence.");
            Add("menu.new_game", "New Game", "Nuova partita", "Nueva partida", "Nouvelle partie");
            Add("menu.continue", "Continue", "Continua", "Continuar", "Continuer");
            Add("menu.quit", "Quit", "Esci", "Salir", "Quitter");
            Add("menu.save_ready", "A save is waiting for you.", "C'è un salvataggio ad aspettarti.", "Hay una partida esperándote.", "Une sauvegarde t'attend.");
            Add("menu.no_save", "No save yet — start a new game.", "Nessun salvataggio: inizia una nuova partita.", "Aún no hay partida: empieza una nueva.", "Pas encore de sauvegarde : commence une partie.");
            Add("menu.overwrite_title", "Start over?", "Ricominciare?", "¿Empezar de nuevo?", "Recommencer ?");
            Add("menu.overwrite_body", "This replaces your current save with a new egg.", "Sostituisce il salvataggio attuale con un nuovo uovo.", "Esto reemplaza tu partida por un huevo nuevo.", "Cela remplace ta sauvegarde par un nouvel œuf.");
            Add("menu.overwrite", "Overwrite", "Sovrascrivi", "Sobrescribir", "Écraser");

            Add("hud.feed", "Feed", "Nutri", "Alimentar", "Nourrir");
            Add("hud.clean", "Clean", "Pulisci", "Limpiar", "Nettoyer");
            Add("hud.bath", "Bath", "Bagno", "Baño", "Bain");
            Add("hud.sleep", "Sleep", "Dormi", "Dormir", "Dormir");
            Add("hud.wake", "Wake", "Sveglia", "Despertar", "Réveiller");
            Add("hud.play", "Play", "Gioca", "Jugar", "Jouer");
            Add("hud.cure", "Cure", "Cura", "Curar", "Soigner");
            Add("hud.nav.inventory", "Bag", "Borsa", "Bolsa", "Sac");
            Add("hud.nav.shop", "Shop", "Negozio", "Tienda", "Boutique");
            Add("hud.nav.games", "Games", "Giochi", "Juegos", "Jeux");
            Add("hud.nav.events", "Events", "Eventi", "Eventos", "Événements");
            Add("hud.nav.achieve", "Goals", "Traguardi", "Logros", "Succès");
            Add("hud.nav.social", "Social", "Social", "Social", "Social");
            Add("hud.nav.profile", "Profile", "Profilo", "Perfil", "Profil");
            Add("hud.nav.settings", "Settings", "Opzioni", "Ajustes", "Réglages");
            Add("hud.coins", "Coins {0}", "Monete {0}", "Monedas {0}", "Pièces {0}");
            Add("hud.gems", "Gems {0}", "Gemme {0}", "Gemas {0}", "Gemmes {0}");
            Add("hud.hunger", "Hunger", "Fame", "Hambre", "Faim");
            Add("hud.energy", "Energy", "Energia", "Energía", "Énergie");
            Add("hud.happiness", "Happiness", "Felicità", "Felicidad", "Bonheur");
            Add("hud.hygiene", "Hygiene", "Igiene", "Higiene", "Hygiène");
            Add("hud.boredom", "Boredom", "Noia", "Aburrimiento", "Ennui");
            Add("hud.health", "Health", "Salute", "Salud", "Santé");

            Add("settings.tab.audio", "Audio", "Audio", "Audio", "Audio");
            Add("settings.tab.graphics", "Graphics", "Grafica", "Gráficos", "Graphismes");
            Add("settings.tab.accessibility", "Access", "Accesso", "Acceso", "Accessibilité");
            Add("settings.tab.controls", "Controls", "Controlli", "Controles", "Commandes");
            Add("settings.tab.language", "Language", "Lingua", "Idioma", "Langue");
            Add("settings.tab.save", "Save", "Salvataggio", "Guardado", "Sauvegarde");
            Add("settings.master", "Master", "Principale", "General", "Général");
            Add("settings.music", "Music", "Musica", "Música", "Musique");
            Add("settings.sfx", "SFX", "Effetti", "Efectos", "Effets");
            Add("settings.ui", "UI", "Interfaccia", "Interfaz", "Interface");
            Add("settings.mute", "Mute", "Muto", "Silencio", "Muet");
            Add("settings.test", "Test sound", "Prova suono", "Probar sonido", "Tester le son");
            Add("settings.quality", "Quality", "Qualità", "Calidad", "Qualité");
            Add("settings.quality.low", "Low", "Bassa", "Baja", "Basse");
            Add("settings.quality.medium", "Medium", "Media", "Media", "Moyenne");
            Add("settings.quality.high", "High", "Alta", "Alta", "Haute");
            Add("settings.fps", "FPS cap", "Limite FPS", "Límite FPS", "Limite FPS");
            Add("settings.vsync", "V-Sync", "V-Sync", "V-Sync", "V-Sync");
            Add("settings.daynight", "Day/Night cycle", "Ciclo giorno/notte", "Ciclo día/noche", "Cycle jour/nuit");
            Add("settings.particles", "Particles", "Particelle", "Partículas", "Particules");
            Add("settings.high_contrast", "High contrast", "Alto contrasto", "Alto contraste", "Contraste élevé");
            Add("settings.large_text", "Large text", "Testo grande", "Texto grande", "Grand texte");
            Add("settings.reduce_motion", "Reduce motion", "Riduci animazioni", "Menos movimiento", "Réduire les animations");
            Add("settings.screen_reader", "Announce toasts", "Annuncia i toast", "Anunciar avisos", "Annoncer les toasts");
            Add("settings.focus", "Stronger focus", "Focus più visibile", "Foco más visible", "Focus plus visible");
            Add("settings.confirm_actions", "Confirm care actions", "Conferma le cure", "Confirmar cuidados", "Confirmer les soins");
            Add("settings.hold_to_act", "Hold to care", "Tieni premuto per curare", "Mantén para cuidar", "Maintenir pour soigner");
            Add("settings.vibration", "Vibration", "Vibrazione", "Vibración", "Vibration");
            Add("settings.saved", "Settings saved.", "Impostazioni salvate.", "Ajustes guardados.", "Réglages enregistrés.");
            Add("settings.backup.none", "No backups yet.", "Nessun backup ancora.", "Aún no hay copias.", "Pas encore de sauvegarde secondaire.");
            Add("settings.backup.restore", "Restore #{0}", "Ripristina #{0}", "Restaurar #{0}", "Restaurer #{0}");
            Add("settings.backup.restored", "Backup restored.", "Backup ripristinato.", "Copia restaurada.", "Sauvegarde restaurée.");
            Add("settings.backup.failed", "Could not restore that backup.", "Impossibile ripristinare quel backup.", "No se pudo restaurar esa copia.", "Impossible de restaurer cette sauvegarde.");
            Add("settings.lang.en", "English", "Inglese", "Inglés", "Anglais");
            Add("settings.lang.it", "Italian", "Italiano", "Italiano", "Italien");
            Add("settings.lang.es", "Spanish", "Spagnolo", "Español", "Espagnol");
            Add("settings.lang.fr", "French", "Francese", "Francés", "Français");

            Add("care.confirm_title", "Care action", "Azione di cura", "Cuidado", "Soin");
            Add("care.confirm_body", "Use {0} now?", "Usare {0} adesso?", "¿Usar {0} ahora?", "Utiliser {0} maintenant ?");

            Add("tutorial.next", "Next", "Avanti", "Siguiente", "Suivant");
            Add("tutorial.skip", "Skip", "Salta", "Omitir", "Passer");
            Add("tutorial.done", "Got it", "Capito", "Entendido", "Compris");
            Add("tutorial.blocked", "Follow the glowing hint first.", "Prima segui il riquadro luminoso.", "Sigue primero el recuadro brillante.", "Suis d'abord le halo lumineux.");
            Add("tutorial.replay", "Replay tutorial", "Rivedi il tutorial", "Repetir tutorial", "Revoir le tutoriel");
            Add("tutorial.complete.toast", "You're ready to care for your pet.", "Sei pronto a prenderti cura del tuo pet.", "Ya puedes cuidar a tu mascota.", "Tu es prêt à choyer ton compagnon.");
            Add("tutorial.welcome.title", "Welcome home", "Benvenuto a casa", "Bienvenido a casa", "Bienvenue chez toi");
            Add("tutorial.welcome.body", "This is your pet's room. Name, rarity, time and coins live up here.", "Questa è la stanza del pet. Nome, rarità, ora e monete stanno qui sopra.", "Esta es la habitación. Nombre, rareza, hora y monedas están arriba.", "Voici la chambre. Nom, rareté, heure et pièces sont en haut.");
            Add("tutorial.stats.title", "Keep an eye on needs", "Tieni d'occhio i bisogni", "Mira las necesidades", "Surveille les besoins");
            Add("tutorial.stats.body", "These bars show hunger, energy, mood, hygiene, boredom and health.", "Queste barre mostrano fame, energia, umore, igiene, noia e salute.", "Estas barras muestran hambre, energía, ánimo, higiene, aburrimiento y salud.", "Ces barres montrent faim, énergie, humeur, hygiène, ennui et santé.");
            Add("tutorial.feed.title", "Time to feed", "Ora di mangiare", "Hora de comer", "L'heure de manger");
            Add("tutorial.feed.body", "Tap Feed. Hover first to preview how stats will change.", "Tocca Nutri. Passa sopra per vedere l'anteprima delle stat.", "Toca Alimentar. Pasa el cursor para ver el cambio de stats.", "Appuie sur Nourrir. Survole pour voir l'aperçu des stats.");
            Add("tutorial.inventory.title", "Your bag", "La tua borsa", "Tu bolsa", "Ton sac");
            Add("tutorial.inventory.body", "Open Inventory to use food, toys and equipment.", "Apri Inventario per usare cibo, giochi e accessori.", "Abre Inventario para usar comida, juguetes y equipo.", "Ouvre Inventaire pour nourriture, jouets et équipement.");
            Add("tutorial.inventory.window.title", "Use what you have", "Usa quello che hai", "Usa lo que tienes", "Utilise ce que tu as");
            Add("tutorial.inventory.window.body", "Select an item, then Use, Equip or Sell. Continue when you're ready.", "Scegli un oggetto, poi Usa, Equipaggia o Vendi. Poi vai avanti.", "Elige un objeto y Usa, Equipa o Vende. Luego sigue.", "Choisis un objet, puis Utiliser, Équiper ou Vendre.");
            Add("tutorial.shop.title", "The shop", "Il negozio", "La tienda", "La boutique");
            Add("tutorial.shop.body", "Open Shop to spend coins and gems on supplies.", "Apri Negozio per spendere monete e gemme.", "Abre Tienda para gastar monedas y gemas.", "Ouvre Boutique pour dépenser pièces et gemmes.");
            Add("tutorial.shop.window.title", "Stock up", "Fai scorta", "Abastécete", "Fais le plein");
            Add("tutorial.shop.window.body", "Browse categories and buy what you need. That's the daily loop.", "Sfoglia le categorie e compra. Questo è il ritmo di ogni giorno.", "Mira las categorías y compra. Ese es el bucle diario.", "Parcours les catégories et achète. Voilà la boucle du jour.");
            Add("tutorial.complete.title", "All set", "Tutto pronto", "Listo", "C'est parti");
            Add("tutorial.complete.body", "Care, decorate, play and come back tomorrow.", "Cura, arreda, gioca e torna domani.", "Cuida, decora, juega y vuelve mañana.", "Soigne, décore, joue et reviens demain.");
        }

        public static void SetLanguage(GameLanguage language)
        {
            _language = language;
        }

        public static void SetLanguageCode(string code)
        {
            SetLanguage(FromCode(code));
        }

        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (Table.TryGetValue(key, out string[] row) && row != null)
            {
                int index = (int)_language;
                if (index >= 0 && index < row.Length && !string.IsNullOrEmpty(row[index]))
                {
                    return row[index];
                }

                return row[0];
            }

            return key;
        }

        public static bool HasKey(string key)
        {
            return !string.IsNullOrEmpty(key) && Table.ContainsKey(key);
        }

        public static IEnumerable<string> Keys => Table.Keys;

        public static string Format(string key, params object[] args)
        {
            return string.Format(Get(key), args);
        }

        public static string WindowTitle(EchoPets.UI.UIWindowId id)
        {
            return Get("window." + id);
        }

        public static GameLanguage FromCode(string code)
        {
            switch ((code ?? "en").Trim().ToLowerInvariant())
            {
                case "it": return GameLanguage.Italian;
                case "es": return GameLanguage.Spanish;
                case "fr": return GameLanguage.French;
                default: return GameLanguage.English;
            }
        }

        public static string ToCode(GameLanguage language)
        {
            switch (language)
            {
                case GameLanguage.Italian: return "it";
                case GameLanguage.Spanish: return "es";
                case GameLanguage.French: return "fr";
                default: return "en";
            }
        }

        private static void Add(string key, string en, string it, string es, string fr)
        {
            Table[key] = new[] { en, it, es, fr };
        }
    }
}
