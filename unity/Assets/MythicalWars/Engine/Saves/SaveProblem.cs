namespace MythicalWars.Engine.Saves
{
    // A save file that could not be read. MovedTo is null when the file stayed in place (input/output error).
    public sealed class SaveProblem
    {
        internal SaveProblem(string file, string movedTo, string message)
        {
            File = file;
            MovedTo = movedTo;
            Message = message;
        }

        public string File { get; }
        public string MovedTo { get; }
        public string Message { get; }
    }
}
