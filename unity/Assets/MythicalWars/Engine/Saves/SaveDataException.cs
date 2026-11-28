using System;

namespace MythicalWars.Engine.Saves
{
    // Message is "<field path>: <problem>".
    public sealed class SaveDataException : Exception
    {
        internal SaveDataException(string message, Exception inner = null) : base(message, inner)
        {
        }
    }
}
