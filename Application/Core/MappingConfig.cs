using Application.Activities.Dtos;
using Application.Comments.Dtos;
using Application.Profiles;
using Domain;
using Mapster;

namespace Application.Core
{
    public static class MappingConfig
    {
        private const string CurrentUsername = "currentUsername";

        // Following is resolved when a projection runs, so the scope must stay open until the query completes.
        public static MapContextScope ViewerScope(string username)
        {
            var scope = MapContextScope.RequiresNew();
            scope.Context.Parameters[CurrentUsername] = username;
            return scope;
        }

        public static TypeAdapterConfig Create()
        {
            var config = new TypeAdapterConfig
            {
                RequireExplicitMapping = true,
                RequireDestinationMemberSource = true,
            };

            config.NewConfig<Activity, Activity>()
                .Ignore(d => d.Attendees, d => d.Comments)
                .AfterMapping((s, d) =>
                {
                    ReplaceItems(d.Attendees, s.Attendees);
                    ReplaceItems(d.Comments, s.Comments);
                });
            // Mapster 10 casts before a .Count property, which makes EF load the whole collection, so these call Count().
            // It also does not null-guard past a method call, so lookups select the value before FirstOrDefault.
            config.NewConfig<Activity, ActivityDto>()
                .Map(d => d.HostUsername, s => s.Attendees.Where(x => x.IsHost).Select(x => x.User.UserName).FirstOrDefault());
            config.NewConfig<ActivityAttendee, AttendeeDto>()
                .Map(d => d.DisplayName, s => s.User.DisplayName)
                .Map(d => d.Username, s => s.User.UserName)
                .Map(d => d.Bio, s => s.User.Bio)
                .Map(d => d.Image, s => s.User.Photos.Where(p => p.IsMain).Select(p => p.Url).FirstOrDefault())
                .Map(d => d.FollowersCount, s => s.User.Followers.Count())
                .Map(d => d.FollowingCount, s => s.User.Followings.Count())
                .Map(d => d.Following,
                    s => s.User.Followers.Any(x => x.Observer.UserName == (string)MapContext.Current.Parameters[CurrentUsername]));

            config.NewConfig<Photo, Photo>();
            config.NewConfig<AppUser, Profiles.Profile>()
                .Map(d => d.Username, s => s.UserName)
                .Map(d => d.Image, s => s.Photos.Where(p => p.IsMain).Select(p => p.Url).FirstOrDefault())
                .Map(d => d.FollowersCount, s => s.Followers.Count())
                .Map(d => d.FollowingCount, s => s.Followings.Count())
                .Map(d => d.Following,
                    s => s.Followers.Any(x => x.Observer.UserName == (string)MapContext.Current.Parameters[CurrentUsername]));

            config.NewConfig<Comment, CommentDto>()
                .Map(d => d.DisplayName, s => s.Author.DisplayName)
                .Map(d => d.Username, s => s.Author.UserName)
                .Map(d => d.Image, s => s.Author == null
                    ? null
                    : s.Author.Photos.Where(x => x.IsMain).Select(x => x.Url).FirstOrDefault());
            config.NewConfig<ActivityAttendee, UserActivityDto>()
                .Map(d => d.Id, s => s.Activity.Id)
                .Map(d => d.Date, s => s.Activity.Date)
                .Map(d => d.Title, s => s.Activity.Title)
                .Map(d => d.Category, s => s.Activity.Category)
                .Map(d => d.HostUsername, s => s.Activity.Attendees.Where(x => x.IsHost).Select(x => x.User.UserName).FirstOrDefault());

            config.Compile();
            config.CompileProjection();
            return config;
        }

        private static void ReplaceItems<T>(ICollection<T> destination, ICollection<T> source)
        {
            destination.Clear();
            foreach (var item in source ?? [])
                destination.Add(item);
        }
    }
}
