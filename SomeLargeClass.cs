namespace Workflows;

public class SomeLargeClass(int i)
{
  public List<int> Integers => [.. Enumerable.Range(0, i).Select(x => x)];
}

public class SmallerClass(string[] channels)
{
  public string[] Channels => channels;
}
