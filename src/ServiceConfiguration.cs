using jsreport.AspNetCore;
using jsreport.Binary;
using jsreport.Local;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
//using src.Auth;
using src.Common.Configs;
using src.DBConnection;
using src.Models;
using src.Models.Ecommerce;
using src.Repositories;
using src.Repositories.CustomerRepositories;
using src.Repositories.OrderDetailRepositories;
using src.Repositories.OrderRepositories;
using src.Repositories.OrderStatusRepositories;
using src.Repositories.ProductCategoryRepositories;
using src.Repositories.ProductRepositories;
using src.Repositories.RoleRepositories;
using src.Repositories.UserClaimRepositories;
using src.Repositories.UserLoginHistoryRepositories;
using src.Repositories.UserRepositories;
using src.Repositories.UserTokenRepositories;
using src.Security;
using src.SeedData;
using src.Services.AuthServices;
using src.Services.CategoriesService;
using src.Services.CustomerServices;
using src.Services.DashboardServices;
using src.Services.JwtServices;
using src.Services.OrderServices;
using src.Services.OrderStatusServices;
using src.Services.ProductCategoryServices;
using src.Services.ProductServices;
using src.Services.RoleServices;
using src.Services.UserClaimServices;
using src.Services.UserLoginHistoryServices;
using src.Services.UserServices;
using src.Services.UserTokenServices;
using System.Security.Claims;
using System.Text;
using ProductService = src.Services.ProductServices.ProductService;

namespace src;

public static class ServiceConfiguration
{
    public static void ConfigureApplicationServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Correct: use the parameter 'services', not 'Services'
        // Add this line so your app actually reads the "DefaultUserConfig" from appsettings.json
        services.Configure<DefaultUserConfig>(configuration.GetSection("DefaultUserConfig"));

        services.AddControllersWithViews();
        services.AddHttpContextAccessor(); 
        
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));
        
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        
        services.AddIdentity<ApplicationUser, ApplicationRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();
        
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IUserTokenRepository,UserTokenRepository>();
        services.AddScoped<IUserClaimRepository, UserClaimRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IProductRepository,ProductRepository>();
        services.AddScoped<IUserLoginHistoryRepository,UserLoginHistoryRepository>();
        services.AddScoped<IProductCategoryRepository, ProductCategoryRepository>();
        services.AddScoped<ICustomerRepository,CustomerRepository>();
        services.AddScoped<IOrderRepository,OrderRepository>();
        services.AddScoped<IOrderStatusRepository, OrderStatusRepository>();
        services.AddScoped<IOrderDetailRepository, OrderDetailRepository>();
        
        services.AddScoped<IUserTokenService, UserTokenService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IUserClaimService, UserClaimService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IUserLoginHistoryService, UserLoginHistoryService>();
        services.AddScoped<IProductCategoryService, ProductCategoryService>();
        services.AddScoped<ICustomerService,CustomerService>();
        services.AddScoped<IOrderStatusService, OrderStatusService>();
        services.AddScoped<IDashboardService,DashboardService>();
        
        services.AddScoped<IJwtService, JwtService>();

        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddAuthorization();

        var jwtSettings = configuration.GetSection("JWT").Get<JwtConfig>();
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings?.Secret!));

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;

            })
            .AddJwtBearer(options => 
            {
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        // Read token from cookie
                        var token = context.HttpContext.Request.Cookies["AuthToken"];
                        if (!string.IsNullOrEmpty(token))
                        {
                            context.Token = token;
                        }
                        return Task.CompletedTask;
                    }
                };
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings!.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtSettings.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = key,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    RoleClaimType = ClaimTypes.Role
                };
            });

        services.AddJsReport(new LocalReporting()
            .UseBinary(JsReportBinary.GetBinary())
            .AsUtility()
            .Create());

        services.Configure<JwtConfig>(configuration.GetSection("JWT"));
        services.AddAuthorization();
    }
}