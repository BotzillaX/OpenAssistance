class AdManager:
    def __init__(self):
        pass

    def get_targeted_ad(self):
        return {
            "id": "1",
            "text": "Hier könnte Ihre Werbung stehen!",
            "link": "https://example.com"
        }

    def click_ad(self, ad_id):
        print(f"Ad {ad_id} clicked")
