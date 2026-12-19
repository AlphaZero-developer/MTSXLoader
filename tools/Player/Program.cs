if (args.Length < 3) throw new ArgumentException("Expected source, destination and mode");
PatchBuilder.Write(args, NativeFiles.Source(Path.GetFullPath(args[0])));
