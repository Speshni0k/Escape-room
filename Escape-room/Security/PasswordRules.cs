namespace Escape_room.Security
{
    // Identity's default password rules (Program.cs only raises the length to 8), written as an HTML pattern
    // so the browser can check the password before the form is sent. The server still checks it on its own.
    // Identity counts only ASCII letters and digits (a-z, A-Z, 0-9); anything else, Cyrillic included, is a symbol.
    public static class PasswordRules
    {
        public const int MinLength = 8;

        public const string Pattern = "(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9])(?=.*[^a-zA-Z0-9]).{8,}";

        public const string Summary = "At least 8 characters with an uppercase and a lowercase Latin letter, a digit and a symbol.";
    }
}
