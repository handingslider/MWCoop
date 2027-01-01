namespace MWCoop
{
    public static class Version
    {
        // dist/make-release.ps1 met à jour uniquement le jeu publié.
        const string Summer = "1.15.135";
        const string Winter = "1.15.100";
#if MSC_BUILD
        public const string Text = Summer;
#else
        public const string Text = Winter;
#endif
    }
}
