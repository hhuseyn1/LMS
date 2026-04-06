using LMS.Domain.Entities;
using LMS.Domain.Models;

namespace LMS.Infrastructure.Extensions;

public static class SessionExtensions
{
    public static SessionModel MapToModel(this Session session)
    {
        return new SessionModel
        {
            Id = session.Id,
            Created = session.Created,
            Expires = session.Expires,
            Refreshed = session.Refreshed
        };
    }
}

