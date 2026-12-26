namespace Janus.Budget.Mud;

/// <summary>
/// Вид главной страницы.
/// </summary>
public enum HomeView
{
    /// <summary>
    /// «Поток»: откуда пришли и куда ушли деньги за период.
    /// </summary>
    Flow,

    /// <summary>
    /// «Время»: остаток две недели назад, сегодня и две недели вперёд.
    /// </summary>
    Time,
}
