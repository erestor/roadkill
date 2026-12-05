using System.IO;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using Roadkill.Core.DependencyResolution;

namespace Roadkill.Web
{
	public class Program
	{
		public static void Main(string[] args)
		{
			WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
			builder.Services.AddRoadkill(builder.Environment.ContentRootPath, GetRoadkillConfigFilePath(builder.Environment));

			WebApplication app = builder.Build();

			if (!app.Environment.IsDevelopment())
				app.UseExceptionHandler("/wiki/servererror");

			app.UseRoadkill();
			app.Run();
		}

		/// <summary>
		/// Skolaris: each deployment (e.g. skolaris.net/help and skolaris.net/napoveda) gets its own settings file,
		/// appsettings.{ASPNETCORE_ENVIRONMENT}.json, selected by the environment name its publish profile writes to
		/// web.config. Roadkill reads and writes (installer) that one file only; when it doesn't exist, appsettings.json
		/// is used as usual.
		/// </summary>
		private static string GetRoadkillConfigFilePath(IHostEnvironment environment)
		{
			string path = Path.Combine(environment.ContentRootPath, $"appsettings.{environment.EnvironmentName}.json");
			return File.Exists(path) ? path : "";
		}
	}
}
