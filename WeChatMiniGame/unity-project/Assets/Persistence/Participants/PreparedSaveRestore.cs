using System;
using InkStone.Persistence.Contracts;

namespace InkStone.Persistence.Participants
{

internal sealed class PreparedSaveRestore<TSnapshot> : IPreparedSaveRestore
{
    private readonly Action<TSnapshot> _restore;
    private readonly TSnapshot _target;
    private readonly TSnapshot _rollback;

    public PreparedSaveRestore(Action<TSnapshot> restore, TSnapshot target, TSnapshot rollback)
    {
        _restore = restore ?? throw new ArgumentNullException(nameof(restore));
        _target = target;
        _rollback = rollback;
    }

    public void Commit() => _restore(_target);

    public void Rollback() => _restore(_rollback);
}
}