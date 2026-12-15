public record Query(string Question, int K = 3)
{
    public bool Valid => !string.IsNullOrWhiteSpace(Question) && Question.Length <= 400 && K is 3 or 5;
}
