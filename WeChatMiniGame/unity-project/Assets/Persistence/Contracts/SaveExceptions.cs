using System;

namespace InkStone.Persistence.Contracts
{

public class SaveException : Exception
{
    public SaveException(string message)
        : base(message)
    {
    }

    public SaveException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

public sealed class SaveCorruptionException : SaveException
{
    public SaveCorruptionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

public sealed class SaveRestoreException : SaveException
{
    public SaveRestoreException(string message, bool rollbackCompleted, Exception innerException)
        : base(message, innerException)
    {
        RollbackCompleted = rollbackCompleted;
    }

    public bool RollbackCompleted { get; }
}

public sealed class SavingBlockedException : SaveException
{
    public SavingBlockedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
}