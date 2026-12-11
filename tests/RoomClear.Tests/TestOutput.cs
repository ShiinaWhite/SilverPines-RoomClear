static class TestOutput
{
    public static string File(string root,string name)
    {
        var folder=Path.Combine(root,"artifacts/release-2.0.4");Directory.CreateDirectory(folder);
        return Path.Combine(folder,name);
    }
}
