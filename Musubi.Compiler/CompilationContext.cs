namespace Musubi.Compiler
{
    public readonly struct CompilationContext
    {
        public readonly MusubiSource Source;
        public readonly ErrorLogger ErrorLogger;
        public readonly FileResolver FileResolver = SystemFileLookup.DefaultFileResolver;

        public CompilationContext(MusubiSource source, ErrorLogger errorLogger)
        {
            Source = source;
            ErrorLogger = errorLogger;
        }

        public CompilationContext(MusubiSource source)
        {
            Source = source;
            ErrorLogger = new(FileResolver);
        }

        public CompilationContext(MusubiSource source, FileResolver fileResolver)
        {
            FileResolver = fileResolver;
            Source = source;
            ErrorLogger = new(FileResolver);
        }
        public CompilationContext(MusubiSource source, ErrorLogger errorLogger, FileResolver fileResolver)
        {
            FileResolver = fileResolver;
            Source = source;
            ErrorLogger = errorLogger;
        }
    }
}
