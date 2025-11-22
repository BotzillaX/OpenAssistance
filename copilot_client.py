import requests
import time
import os
import json
import threading
import webbrowser

class CopilotClient:
    def __init__(self):
        self.client_id = "Iv1.b507a08c87ecfe98" # VS Code Client ID
        self.token_url = "https://github.com/login/oauth/access_token"
        self.device_code_url = "https://github.com/login/device/code"
        self.user_agent = "ZenFlow/1.0"
        self.access_token = self.load_token()
        self.copilot_token = None
        self.token_lock = threading.Lock()

    def load_token(self):
        # Try to load from local file
        try:
            if os.path.exists("copilot_token.json"):
                with open("copilot_token.json", "r") as f:
                    data = json.load(f)
                    return data.get("access_token")
        except:
            pass
        return None

    def save_token(self, token):
        with open("copilot_token.json", "w") as f:
            json.dump({"access_token": token}, f)
        self.access_token = token

    def authenticate(self, callback_display_code):
        """
        Initiates device flow.
        callback_display_code: function(user_code, verification_uri) to show to user.
        Returns: access_token or None
        """
        # 1. Request device code
        headers = {"Accept": "application/json", "User-Agent": self.user_agent}
        data = {"client_id": self.client_id, "scope": "read:user"} # Copilot requires minimal scope, usually handled by the app flow
        
        # Note: For Copilot specifically, we might need a different scope or flow.
        # But standard GitHub device flow usually works for getting a GH token.
        # However, to use Copilot, the token must have Copilot access.
        # The VS Code client ID usually grants this if the user has a subscription.
        
        resp = requests.post(self.device_code_url, json=data, headers=headers)
        if resp.status_code != 200:
            print(f"Error getting device code: {resp.text}")
            return None
            
        resp_data = resp.json()
        device_code = resp_data.get("device_code")
        user_code = resp_data.get("user_code")
        verification_uri = resp_data.get("verification_uri")
        interval = resp_data.get("interval", 5)
        expires_in = resp_data.get("expires_in", 900)

        print(f"Dein Code ist: {user_code}") # Backup print
        callback_display_code(user_code, verification_uri)
        
        # Open browser
        webbrowser.open(verification_uri)

        # 2. Poll for token
        start_time = time.time()
        while time.time() - start_time < expires_in:
            time.sleep(interval)
            
            data = {
                "client_id": self.client_id,
                "device_code": device_code,
                "grant_type": "urn:ietf:params:oauth:grant-type:device_code"
            }
            resp = requests.post(self.token_url, json=data, headers=headers)
            resp_data = resp.json()
            
            if "access_token" in resp_data:
                token = resp_data["access_token"]
                self.save_token(token)
                return token
            
            if "error" in resp_data:
                if resp_data["error"] == "authorization_pending":
                    continue
                elif resp_data["error"] == "slow_down":
                    interval += 5
                else:
                    print(f"Error polling: {resp_data['error']}")
                    return None
                    
        return None

    def get_copilot_token(self):
        if not self.access_token:
            return None
            
        # Exchange GH token for Copilot token
        url = "https://api.github.com/copilot_internal/v2/token"
        headers = {
            "Authorization": f"token {self.access_token}",
            "User-Agent": self.user_agent
        }
        
        resp = requests.get(url, headers=headers)
        if resp.status_code == 200:
            data = resp.json()
            return data.get("token")
        else:
            print(f"Failed to get Copilot token: {resp.status_code} {resp.text}")
            return None

    def generate_joke(self, context_word):
        """
        Generates a joke using Copilot API.
        context_word: "Inhale", "Exhale", etc.
        """
        if not self.access_token:
            return "Bitte anmelden für Witze!"

        # Refresh copilot token if needed (simple caching could be added)
        # For now, fetch every time or cache in instance
        if not self.copilot_token:
            self.copilot_token = self.get_copilot_token()
            
        if not self.copilot_token:
            return "Fehler bei Copilot Auth."

        url = "https://api.githubcopilot.com/chat/completions"
        headers = {
            "Authorization": f"Bearer {self.copilot_token}",
            "Editor-Version": "vscode/1.85.1",
            "User-Agent": self.user_agent
        }
        
        prompt = f"Erzähle einen sehr kurzen, harmlosen, lustigen Witz oder ein motivierendes Zitat passend zum Thema '{context_word}' (Atmen/Entspannung). Maximal 1 Satz. Auf Deutsch."
        
        data = {
            "messages": [
                {"role": "system", "content": "Du bist ein hilfreicher Assistent, der kurze Witze erzählt."},
                {"role": "user", "content": prompt}
            ],
            "model": "gpt-3.5-turbo",
            "temperature": 0.7,
            "max_tokens": 60
        }
        
        try:
            resp = requests.post(url, json=data, headers=headers)
            if resp.status_code == 200:
                result = resp.json()
                content = result["choices"][0]["message"]["content"]
                return content.strip()
            else:
                print(f"API Error: {resp.status_code} {resp.text}")
                # If 401, maybe token expired
                if resp.status_code == 401:
                    self.copilot_token = None # Force refresh next time
                return "Konnte Witz nicht laden."
        except Exception as e:
            print(f"Exception: {e}")
            return "Fehler."

