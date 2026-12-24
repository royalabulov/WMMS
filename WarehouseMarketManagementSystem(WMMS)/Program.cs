using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using WMMS.BLL.Model.Exception;
using WMMS.BLL;
using WMMS.BLL.Services.Interface;
using WMMS.DAL;
using WMMS.DAL.Context;
using WMMS.Domain.Entities;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var services = builder.Services;
var Configuration = builder.Configuration;

var jwtSecret = Configuration["AppSettings:Secret"];

// HMAC-SHA256 needs a key of at least 32 bytes.
if (string.IsNullOrWhiteSpace(jwtSecret) || Encoding.UTF8.GetByteCount(jwtSecret) < 32)
{
	throw new InvalidOperationException("AppSettings:Secret is missing or shorter than 32 bytes. Set it with user secrets or the AppSettings__Secret environment variable.");
}

services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
services.AddEndpointsApiExplorer();
services.AddSwaggerGen();


services.BusinessLogicInjection();
services.DataAccessDependencyInjectionMethod(Configuration);
services.AddControllers();



services.AddControllers(opt => opt.Filters.Add<GlobalExceptionHandler>());

services.AddIdentity<AppUser, AppRole>(op =>
{
	op.Lockout.MaxFailedAccessAttempts = 5;
	op.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
}).AddEntityFrameworkStores<AppDBContext>().AddDefaultTokenProviders();



services.AddCors(options =>
{
	options.AddPolicy("AllowAll", policy =>
	{
		policy.AllowAnyOrigin()
			  .AllowAnyMethod()
			  .AllowAnyHeader();
	});
});


services.AddSwaggerGen(c =>
{
	c.SwaggerDoc("v1", new OpenApiInfo { Title = "WMMS API", Version = "v1" });
	c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
	{
		In = ParameterLocation.Header,
		Description = "Please insert JWT with Bearer into field",
		Name = "Authorization",
		Type = SecuritySchemeType.Http,
		Scheme = "Bearer"
	});
	c.AddSecurityRequirement(new OpenApiSecurityRequirement {
		{
			new OpenApiSecurityScheme
				{
				   Reference = new OpenApiReference
				   {
					  Type = ReferenceType.SecurityScheme,
					  Id = "Bearer"
				   }
			},
			new string[] { }
		}
	});
});


services.ConfigureApplicationCookie((configure) =>
{
	configure.Events.OnRedirectToLogin = context =>
	{
		context.Response.StatusCode = StatusCodes.Status401Unauthorized;
		return Task.CompletedTask;
	};
});


services.AddAuthentication(options =>
{
	options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
	options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
	options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(o =>
{
	o.Events = new JwtBearerEvents
	{
		OnAuthenticationFailed = context =>
		{

			return Task.CompletedTask;
		}
	};
	o.TokenValidationParameters = new TokenValidationParameters
	{
		ValidIssuer = Configuration["AppSettings:ValidIssuer"],
		ValidAudience = Configuration["AppSettings:ValidAudience"],
		IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
		ValidateIssuer = true,
		ValidateAudience = true,
		ValidateLifetime = true,
		ValidateIssuerSigningKey = true,
		ClockSkew = TimeSpan.Zero

	};
});


var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
	await scope.ServiceProvider.GetRequiredService<IRoleSeedService>().SeedAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}



app.UseCors("AllowAll");

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
