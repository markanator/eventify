using Application.Core;
using Application.Interfaces;
using MapsterMapper;
using Domain;
using FluentValidation;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Persistence;

namespace Application.Activities
{
    public class Create
    {
        public class Command : IRequest<Results<Unit>>
        {
            public Activity NewActivity { get; set; }
        }

        public class CommandValidator : AbstractValidator<Command>
        {
            public CommandValidator()
            {
                RuleFor(c => c.NewActivity).SetValidator(new ActivityValidator());
            }
        }

        public class Handler : IRequestHandler<Command, Results<Unit>>
        {
            private readonly DataContext _context;
            private readonly IUserAccessor _userAccessor;
            private readonly IMapper _mapperService;

            public Handler(DataContext context, IUserAccessor userAccessor, IMapper mapper)
            {
                _context = context;
                _userAccessor = userAccessor;
                _mapperService = mapper;
            }

            public async ValueTask<Results<Unit>> Handle(Command request, CancellationToken cancellationToken)
            {
                // get logged in user user
                var user = await _context.Users.FirstOrDefaultAsync(x => x.UserName == _userAccessor.GetUsername());
                // never save the request graph: copy its writable fields into a new activity
                var activity = _mapperService.Map<Activity>(request.NewActivity);
                // create attendee
                var attendee = new ActivityAttendee
                {
                    User = user,
                    Activity = activity,
                    IsHost = true,
                };
                activity.Attendees.Add(attendee);

                // save activity with relations to mem + table
                _context.Activities.Add(activity);
                var res = await _context.SaveChangesAsync() > 0;
                if (!res) return Results<Unit>.Failure("Failed to create activity");
                // command don't return anything, this is for our controller
                return Results<Unit>.Success(Unit.Value);
            }
        }
    }
}
