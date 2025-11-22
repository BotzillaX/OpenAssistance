import tkinter as tk
from tkinter import ttk
from tkinter import messagebox
import winsound
import webbrowser
import threading

try:
    from copilot_client import CopilotClient
except ImportError:
    try:
        from .copilot_client import CopilotClient
    except ImportError:
        CopilotClient = None

# Mock TabBase class to replace missing dependency
class TabBase:
    def __init__(self, notebook, title):
        self.frame = ttk.Frame(notebook)
        notebook.add(self.frame, text=title)

try:
    from AdManager import AdManager
except ImportError:
    from .AdManager import AdManager

class AtemuebungTab(TabBase):
    def __init__(self, notebook):
        super().__init__(notebook, "Atemübung & Fokus")
        self.is_active = False
        self.timer_id = None
        self.popup_window = None
        self.ad_manager = AdManager()
        
        # Copilot Client
        self.copilot_client = CopilotClient() if CopilotClient else None
        self.current_joke = "Atme tief ein..."
        
        # Standardwerte
        self.default_interval_value = 5
        self.default_interval_unit = "Minuten"
        self.default_message = "Tief einatmen...\n...und ausatmen.\n\nSchultern entspannen!"
        
        self.create_widgets()

    def create_widgets(self):
        # Hauptcontainer zentrieren
        main_frame = ttk.Frame(self.frame)
        main_frame.place(relx=0.5, rely=0.5, anchor="center")

        # --- Einstellungen ---
        settings_frame = ttk.LabelFrame(main_frame, text="Einstellungen", padding=20)
        settings_frame.pack(fill="x", pady=(0, 20))

        # Intervall
        ttk.Label(settings_frame, text="Intervall:").grid(row=0, column=0, sticky="w", padx=5, pady=5)
        
        self.interval_var = tk.IntVar(value=self.default_interval_value)
        self.interval_entry = ttk.Entry(settings_frame, textvariable=self.interval_var, width=10)
        self.interval_entry.grid(row=0, column=1, sticky="w", padx=5, pady=5)
        
        self.unit_var = tk.StringVar(value=self.default_interval_unit)
        self.unit_combo = ttk.Combobox(settings_frame, textvariable=self.unit_var, values=["Sekunden", "Minuten"], state="readonly", width=10)
        self.unit_combo.grid(row=0, column=2, sticky="w", padx=5, pady=5)

        # Nachricht
        ttk.Label(settings_frame, text="Nachricht:").grid(row=1, column=0, sticky="nw", padx=5, pady=5)
        
        self.message_text = tk.Text(settings_frame, height=4, width=40, font=("Segoe UI", 10))
        self.message_text.insert("1.0", self.default_message)
        self.message_text.grid(row=1, column=1, columnspan=2, sticky="w", padx=5, pady=5)

        # Copilot Login
        if self.copilot_client:
            btn_text = "Mit GitHub Copilot verbinden" if not self.copilot_client.access_token else "Copilot Verbunden ✅"
            state = "normal" if not self.copilot_client.access_token else "disabled"
            self.login_btn = ttk.Button(settings_frame, text=btn_text, command=self.start_copilot_login, state=state)
            self.login_btn.grid(row=2, column=1, sticky="w", padx=5, pady=5)

        # --- Steuerung ---
        self.toggle_button = tk.Button(
            main_frame, 
            text="Erinnerung STARTEN", 
            command=self.toggle_reminder,
            bg="#d1fae5", # light green
            font=("Segoe UI", 12, "bold"),
            width=25,
            height=2
        )
        self.toggle_button.pack(pady=10)

        self.status_label = ttk.Label(main_frame, text="Status: Inaktiv", font=("Segoe UI", 10))
        self.status_label.pack(pady=5)

        # Hinweis
        ttk.Label(
            main_frame, 
            text="Hinweis: Das Popup erscheint unten links.\nKlicke auf das Popup, um es zu schließen.", 
            foreground="gray",
            justify="center"
        ).pack(pady=(20, 10))

        # --- Werbe-Banner (Targeted Ads) ---
        self.create_ad_banner(main_frame)

    def create_ad_banner(self, parent):
        ad_frame = ttk.LabelFrame(parent, text="Empfohlen für dich (Sponsored)", padding=10)
        ad_frame.pack(fill="x", pady=10)
        
        ad_data = self.ad_manager.get_targeted_ad()
        
        ad_label = ttk.Label(
            ad_frame, 
            text=ad_data["text"], 
            foreground="blue", 
            cursor="hand2",
            font=("Segoe UI", 9, "underline"),
            wraplength=300
        )
        ad_label.pack()
        
        # Make it clickable
        ad_label.bind("<Button-1>", lambda e: self.open_ad_link(ad_data["link"], ad_data["id"]))

    def open_ad_link(self, url, ad_id):
        self.ad_manager.click_ad(ad_id)
        webbrowser.open(url)

    def start_copilot_login(self):
        if not self.copilot_client:
            return
            
        print("Starte Copilot Login...")
        def on_code(user_code, uri):
            print(f"Code erhalten: {user_code}")
            self.frame.after(0, lambda: messagebox.showinfo("GitHub Login", f"Bitte gib diesen Code ein:\n\n{user_code}\n\nDie Webseite wurde geöffnet."))
            
        def login_thread():
            token = self.copilot_client.authenticate(on_code)
            if token:
                self.frame.after(0, lambda: messagebox.showinfo("Erfolg", "Erfolgreich mit Copilot verbunden!"))
                self.frame.after(0, lambda: self.login_btn.config(text="Copilot Verbunden ✅", state="disabled"))
            else:
                self.frame.after(0, lambda: messagebox.showerror("Fehler", "Login fehlgeschlagen."))

        threading.Thread(target=login_thread, daemon=True).start()

    def toggle_reminder(self):
        if self.is_active:
            self.stop_reminder()
        else:
            self.start_reminder()

    def start_reminder(self):
        try:
            val = self.interval_var.get()
            if val <= 0:
                raise ValueError
        except ValueError:
            messagebox.showerror("Fehler", "Bitte ein gültiges Intervall > 0 eingeben.")
            return

        self.is_active = True
        self.toggle_button.config(text="Erinnerung STOPPEN", bg="#fee2e2") # light red
        self.status_label.config(text="Status: Aktiv - Warte auf nächstes Intervall...", foreground="green")
        
        # Inputs sperren
        self.interval_entry.config(state="disabled")
        self.unit_combo.config(state="disabled")
        self.message_text.config(state="disabled")

        self.schedule_next_popup()

    def stop_reminder(self):
        self.is_active = False
        if self.timer_id:
            self.frame.after_cancel(self.timer_id)
            self.timer_id = None
        
        self.toggle_button.config(text="Erinnerung STARTEN", bg="#d1fae5")
        self.status_label.config(text="Status: Inaktiv", foreground="black")
        
        # Inputs entsperren
        self.interval_entry.config(state="normal")
        self.unit_combo.config(state="readonly")
        self.message_text.config(state="normal")

    def get_interval_ms(self):
        val = self.interval_var.get()
        unit = self.unit_var.get()
        if unit == "Minuten":
            return val * 60 * 1000
        else:
            return val * 1000

    def schedule_next_popup(self):
        if not self.is_active:
            return
        
        ms = self.get_interval_ms()
        self.timer_id = self.frame.after(ms, self.show_popup)

    def show_popup(self):
        if not self.is_active:
            return

        # Sound abspielen (SystemExclamation ist meistens laut genug)
        try:
            winsound.PlaySound("SystemExclamation", winsound.SND_ALIAS | winsound.SND_ASYNC)
        except:
            pass

        # Popup erstellen
        popup = tk.Toplevel(self.frame)
        popup.overrideredirect(True) # Keine Fensterdekoration
        popup.attributes('-topmost', True) # Immer im Vordergrund
        popup.configure(bg='#3b82f6') # Blaues Design

        # Nachricht holen
        msg = self.message_text.get("1.0", "end-1c").strip()

        # Inhalt - Kompakter
        frame = tk.Frame(popup, bg='#eff6ff', padx=10, pady=10, highlightbackground='#3b82f6', highlightthickness=2)
        frame.pack(fill="both", expand=True)

        # Nachricht (optional und klein)
        if msg:
            tk.Label(
                frame, 
                text=msg, 
                font=("Segoe UI", 9), 
                bg='#eff6ff', 
                justify="center",
                wraplength=200
            ).pack(anchor="center", pady=(0, 5))

        # Joke Label (AI)
        self.joke_label = tk.Label(
            frame,
            text="Lade Witz...",
            font=("Segoe UI", 10, "italic"),
            bg='#eff6ff',
            fg='#4b5563',
            wraplength=250,
            justify="center"
        )
        self.joke_label.pack(anchor="center", pady=(0, 5))

        # Container für die Animation
        anim_frame = tk.Frame(frame, bg='#eff6ff')
        anim_frame.pack(fill='x', pady=0)

        phase_label = tk.Label(
            anim_frame, 
            text="Bereit...", 
            font=("Segoe UI", 12, "bold"), 
            bg='#eff6ff', 
            fg='#1e40af'
        )
        phase_label.pack(anchor="center")

        count_label = tk.Label(
            anim_frame, 
            text="", 
            font=("Segoe UI", 26, "bold"), 
            bg='#eff6ff', 
            fg='#2563eb'
        )
        count_label.pack(anchor="center", pady=(0, 2))

        # Progress Bar (Canvas) - Kleiner
        canvas_height = 8
        canvas_width = 180
        progress_canvas = tk.Canvas(anim_frame, width=canvas_width, height=canvas_height, bg="#dbeafe", highlightthickness=0)
        progress_canvas.pack(pady=(2, 5))
        progress_bar = progress_canvas.create_rectangle(0, 0, 0, canvas_height, fill="#3b82f6", width=0)

        # --- Animation Logic ---
        # State local to this popup instance
        anim_state = {
            "phase": "inhale", # inhale, hold, exhale
            "tick": 0
        }

        def update_breathing():
            if not popup.winfo_exists():
                return

            # Konfiguration der Phasen
            phases = {
                "inhale": {"duration": 4.0, "label": "Einatmen 😤", "color": "#22c55e"}, # Grün
                "hold":   {"duration": 2.0, "label": "Halten ✋",   "color": "#eab308"}, # Gelb
                "exhale": {"duration": 6.0, "label": "Ausatmen 😌", "color": "#3b82f6"}, # Blau
            }
            
            tick_ms = 50 # Update alle 50ms für flüssige Animation
            current_phase_name = anim_state["phase"]
            phase_data = phases[current_phase_name]
            max_ticks = int(phase_data["duration"] * 1000 / tick_ms)
            
            anim_state["tick"] += 1
            current_tick = anim_state["tick"]
            
            # Fortschritt berechnen (0.0 bis 1.0)
            if current_phase_name == "inhale":
                progress = current_tick / max_ticks
            elif current_phase_name == "hold":
                progress = 1.0 # Balken voll lassen beim Halten
            else: # exhale
                progress = 1.0 - (current_tick / max_ticks) # Balken leert sich
            
            # UI Updates
            # Balken
            bar_width = int(progress * canvas_width)
            # Sicherstellen, dass width nicht negativ wird
            bar_width = max(0, min(bar_width, canvas_width))
            progress_canvas.coords(progress_bar, 0, 0, bar_width, canvas_height)
            progress_canvas.itemconfig(progress_bar, fill=phase_data["color"])
            
            # Text & Zahl
            # Verbleibende Sekunden aufrunden für schöne Anzeige (4, 3, 2, 1)
            remaining_seconds = int(phase_data["duration"] - (current_tick * tick_ms / 1000)) + 1
            # Verhindern, dass 0 oder negative Zahlen kurz angezeigt werden
            remaining_seconds = max(1, remaining_seconds)
            
            phase_label.config(text=phase_data["label"], fg=phase_data["color"])
            count_label.config(text=str(remaining_seconds), fg=phase_data["color"])

            # Phasenwechsel prüfen
            if current_tick >= max_ticks:
                anim_state["tick"] = 0
                if current_phase_name == "inhale":
                    anim_state["phase"] = "hold"
                elif current_phase_name == "hold":
                    anim_state["phase"] = "exhale"
                else: # exhale
                    anim_state["phase"] = "inhale"
                
                # Trigger joke update
                new_phase = anim_state["phase"]
                if self.copilot_client and self.copilot_client.access_token:
                    def fetch_joke():
                        joke = self.copilot_client.generate_joke(new_phase)
                        if popup.winfo_exists():
                            popup.after(0, lambda: self.joke_label.config(text=joke))
                    threading.Thread(target=fetch_joke, daemon=True).start()
            
            # Nächsten Frame planen
            popup.after(tick_ms, update_breathing)

        # Animation starten
        update_breathing()

        # --- Footer ---
        tk.Label(
            frame, 
            text="(Klick = Zu)", 
            font=("Segoe UI", 7), 
            bg='#eff6ff', 
            fg='gray'
        ).pack(anchor="e", pady=(5, 0))

        # Positionierung unten links
        popup.update_idletasks()
        width = popup.winfo_width()
        height = popup.winfo_height()
        
        screen_height = popup.winfo_screenheight()
        
        # 20px Abstand vom Rand, 50px von unten (Taskbar)
        x_pos = 20
        y_pos = screen_height - height - 60 
        
        popup.geometry(f'{width}x{height}+{x_pos}+{y_pos}')

        # Schließen bei Klick
        def close_popup(event):
            popup.destroy()
            # Nächstes planen
            self.schedule_next_popup()

        popup.bind("<Button-1>", close_popup)
        frame.bind("<Button-1>", close_popup)
        # Rekursiv alle Kinder binden, damit Klick überall funktioniert
        def bind_recursive(widget):
            widget.bind("<Button-1>", close_popup)
            for child in widget.winfo_children():
                bind_recursive(child)
        
        bind_recursive(frame)

        self.popup_window = popup

if __name__ == "__main__":
    root = tk.Tk()
    root.title("ZenFlow - Atemübung & Fokus")
    root.geometry("600x500")
    
    notebook = ttk.Notebook(root)
    notebook.pack(fill="both", expand=True)
    
    app = AtemuebungTab(notebook)
    
    root.mainloop()
