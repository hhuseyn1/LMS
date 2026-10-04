using LMS.Application.Interfaces;
using LMS.Domain.Exceptions;
using LMS.Domain.Enums;
using LMS.Domain.Models;
using LMS.Domain.Models.Requests;
using LMS.API.Configs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;

namespace LMS.API.Controllers;

[Route("Api/V1.0/News")]
[Authorize]  
public class NewsController(INewsService newsService) : BaseApiController
{
    private readonly INewsService _newsService = newsService;

    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<Page<NewsModel>> GetAllNewsAsync(int skip = 0, int take = 15, string? filterBy = null, string? filterValue = null, string? orderBy = null, bool isDescending = false, NewsTypes? type = null)
    {
        return await _newsService.GetNewsAsync(skip, take, filterBy, filterValue, orderBy, isDescending, type);
    }

    [HttpGet("Public")]
    [AllowAnonymous]
    public async Task<Page<NewsModel>> GetPublicNewsAsync(int skip = 0, int take = 15, string? orderBy = null, bool isDescending = false)
    {
        return await _newsService.GetNewsByTypeAsync(NewsTypes.Public, skip, take, orderBy, isDescending);
    }

    [HttpGet("Teacher")]
    [Authorize(Roles = "Admin,Manager,Teacher")]
    public async Task<Page<NewsModel>> GetTeacherNewsAsync(int skip = 0, int take = 15, string? orderBy = null, bool isDescending = false)
    {
        return await _newsService.GetNewsByTypeAsync(NewsTypes.Teacher, skip, take, orderBy, isDescending);
    }

    [HttpGet("{newsId}")]
    [Authorize(Roles = "Admin,Manager,Teacher,Student")]
    public async Task<NewsModel> GetNewsByIdAsync(Guid newsId)
    {
        var userRole = GetUserRole();
        return await _newsService.GetNewsByIdAsync(newsId, userRole);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Manager")]
    public async Task CreateNewsAsync(CreateNewsRequest request)
    {
        await _newsService.CreateNewsAsync(request);
    }

    [EnableRateLimiting(RateLimitPolicies.Uploads)]
    [HttpPost("Banner:Upload")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<string> UploadBannerAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            throw new ParameterValidationException(nameof(file), "Choose an image to upload.");

        await using var stream = file.OpenReadStream();
        return await _newsService.UploadBannerAsync(stream, file.FileName);
    }

    [HttpPut("{newsId}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task UpdateNewsAsync(Guid newsId, UpdateNewsRequest request)
    {
        await _newsService.UpdateNewsAsync(newsId, request);
    }

    [HttpDelete("{newsId}")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task DeleteNewsAsync(Guid newsId)
    {
        await _newsService.DeleteNewsAsync(newsId);
    }
}