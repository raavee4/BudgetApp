using BudgetApp.Common.Exceptions;

namespace BudgetApp.Common;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    public ExceptionHandlingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (AppException ex)
        {
            context.Response.StatusCode = ex.StatusCode;
            await context.Response.WriteAsJsonAsync(new
            {
                message = ex.Message
            });
        }
        catch (Exception ex)
        {
            context.Response.StatusCode = 500;
            //await context.Response.WriteAsJsonAsync(new
            //{
            //    error = "An unexpected error occured."
            //});
            await context.Response.WriteAsJsonAsync(new
            {
                message = ex.InnerException?.Message ?? ex.Message
            });
        }
    }
}
