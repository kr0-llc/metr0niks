namespace Hardlight.Netplay
{
    // The pilot name rule: a saved or OS name is used only when it says something. WebGL reports the OS user as the literal
    // "web_user", so two web pilots would look the same; an unset name is "" here and the host shows "Pilot N" for the slot.
    public static class PilotNames
    {
        public const int MaxLength = 20;

        // The name to send, or "" when it is unset (empty, blank or "web_user", any case). Cut to MaxLength characters.
        public static string Clean(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "";
            name = name.Trim();
            if (string.Equals(name, "web_user", System.StringComparison.OrdinalIgnoreCase)) return "";
            return name.Length > MaxLength ? name.Substring(0, MaxLength) : name;
        }

        // What the host stores for a slot (0-based): the cleaned name, or "Pilot N".
        public static string ForSlot(string name, int slot)
        {
            var n = Clean(name);
            return n.Length > 0 ? n : "Pilot " + (slot + 1);
        }
    }
}
