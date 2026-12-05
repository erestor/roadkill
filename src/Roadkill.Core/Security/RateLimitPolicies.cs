using System;
using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace Roadkill.Core.Security
{
	/// <summary>
	/// Per client IP request limits for the endpoints that are expensive or can be abused: logging in (password guessing),
	/// the account emails (signup, password reset) and the search. Applied with [EnableRateLimiting(...)].
	/// </summary>
	/// <remarks>
	/// The client is identified by the connection's remote IP address. Behind a reverse proxy or CDN, forwarded headers
	/// must be configured first, otherwise every client shares the proxy's address (and its limit).
	/// </remarks>
	public static class RateLimitPolicies
	{
		/// <summary>
		/// Login, signup and password reset posts: 10 per 5 minutes per IP.
		/// </summary>
		public const string Login = "login";

		/// <summary>
		/// Searches (web page and REST api): 30 per minute per IP.
		/// </summary>
		public const string Search = "search";

		internal static void AddRoadkillRateLimits(this IServiceCollection services)
		{
			services.AddRateLimiter(options =>
			{
				options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
				options.OnRejected = async (context, cancellationToken) =>
				{
					HttpResponse response = context.HttpContext.Response;
					if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter))
						response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

					response.ContentType = "text/plain; charset=utf-8";
					await response.WriteAsync("Too many requests. Please wait a few minutes and try again.", cancellationToken);
				};

				options.AddPolicy(Login, httpContext => RateLimitPartition.GetFixedWindowLimiter(GetClientKey(httpContext),
					_ => new FixedWindowRateLimiterOptions()
					{
						PermitLimit = 10,
						Window = TimeSpan.FromMinutes(5),
						QueueLimit = 0
					}));

				options.AddPolicy(Search, httpContext => RateLimitPartition.GetSlidingWindowLimiter(GetClientKey(httpContext),
					_ => new SlidingWindowRateLimiterOptions()
					{
						PermitLimit = 30,
						Window = TimeSpan.FromMinutes(1),
						SegmentsPerWindow = 6,
						QueueLimit = 0
					}));
			});
		}

		private static string GetClientKey(HttpContext httpContext)
		{
			return httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
		}
	}
}
