namespace Musubi.Compiler
{
    public delegate string FileResolver(string target, string from, out string resolvedTo);

    public static class SystemFileLookup
    {
        public static readonly List<string> MusubiLibraryDirs =
        [
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".musubi/"
            ),
        ];

        public static FileResolver DefaultFileResolverWithExtraPaths(
            Dictionary<string, string> extraPaths
        )
        {
            string resolve(string path, string relativeTo, out string resolvedTo)
            {
                if (extraPaths.TryGetValue(path, out string? source))
                {
                    resolvedTo = path;
                    return source;
                }

                return DefaultFileResolver(path, relativeTo, out resolvedTo);
            }
            return resolve;
        }

        public static string DefaultFileResolver(
            string path,
            string relativeTo,
            out string resolvedTo
        )
        {
            resolvedTo = GetPath(path, relativeTo);
            return File.ReadAllText(resolvedTo);
        }

        public static string GetPath(string path, string relativeTo)
        {
            if (path.StartsWith("~/"))
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    path[2..]
                );
            }
            else if (Path.IsPathFullyQualified(path))
            {
                return path;
            }

            string relative = getPath(path, relativeTo);
            if (File.Exists(relative))
            {
                return relative;
            }

            foreach (string dir in MusubiLibraryDirs.Where(Path.IsPathFullyQualified))
            {
                string ret = getPath(path, dir);
                if (File.Exists(ret))
                {
                    return ret;
                }
            }
            throw new FileNotFoundException(
                "The requested module couldn't be found in any of the library directories."
            );
        }

        private static string getPath(string path, string relativeTo)
        {
            path = Path.GetFullPath(path, relativeTo);
            if (Directory.Exists(path))
            {
                path = Path.Combine(path, "module.mbim");
            }
            return path;
        }
    }
}
