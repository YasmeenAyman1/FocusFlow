using FocusFlow.BLL.DTOs;
using FocusFlow.BLL.Interfaces;
using FocusFlow.BLL.Mappers;
using FocusFlow.BLL.Validators;
using FocusFlow.DAL.Entities;
using FocusFlow.DAL.UnitOfWork;

namespace FocusFlow.BLL.Services;

public class GoalService : IGoalService
{
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;

    public GoalService(IUnitOfWork uow, IClock clock)
    {
        _uow = uow;
        _clock = clock;
    }

    public async Task<IReadOnlyList<GoalDto>> GetGoalsAsync(int userId, CancellationToken cancellationToken = default)
    {
        var goals = await _uow.Goals.GetForUserAsync(userId, cancellationToken);
        return goals.Select(GoalMapper.ToDto).ToList();
    }

    public async Task<GoalDto> UpdateGoalAsync(int userId, string goalType, UpdateGoalRequest request, CancellationToken cancellationToken = default)
    {
        var type = InputValidator.GoalType(goalType);
        var target = InputValidator.PositiveTarget(request.TargetTasks);
        var goal = await _uow.Goals.GetAsync(userId, type, cancellationToken);

        if (goal is null)
        {
            goal = new Goal
            {
                UserId = userId,
                GoalType = type,
                TargetTasks = target,
                StartDate = DateOnly.FromDateTime(_clock.UtcNow)
            };
            await _uow.Goals.AddAsync(goal, cancellationToken);
        }
        else
        {
            goal.TargetTasks = target;
        }

        await _uow.SaveChangesAsync(cancellationToken);
        return GoalMapper.ToDto(goal);
    }
}
