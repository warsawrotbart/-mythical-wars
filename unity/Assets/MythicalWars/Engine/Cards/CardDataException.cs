using System;

namespace MythicalWars.Engine.Cards
{
    public sealed class CardDataException : Exception
    {
        internal CardDataException(string message, Exception inner = null) : base(message, inner)
        {
        }
    }
}
