// @trace DR-14 DR-16
namespace ZombieDoomsday.Input
{
    /// <summary>
    /// Input source abstraction. Implementations sample engine input once per frame;
    /// swapping the implementation must not require changes in session or gameplay code.
    /// </summary>
    public interface IInputSource
    {
        InputSnapshot Sample();
    }
}
