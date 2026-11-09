namespace InkStone.Global.Contracts.Content
{
    public static class DeliveryCandidateOrder
    {
        public static bool IsPreferred(int score, string id, int? selectedScore, string selectedId) =>
            !selectedScore.HasValue || score < selectedScore.Value ||
            score == selectedScore.Value && string.CompareOrdinal(id, selectedId) < 0;
    }
}
