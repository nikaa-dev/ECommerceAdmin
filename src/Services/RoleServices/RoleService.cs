using ClosedXML.Excel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using src.DBConnection;
using src.DTO.RoleDto;
using src.Extensions.Pagenations;
using src.Models;
using src.Security;
using System.Security.Claims;

namespace src.Services.RoleServices;

public class RoleService(
    RoleManager<ApplicationRole> roleManager,
    UserManager<ApplicationUser> userManager ,
    ApplicationDbContext context
    ) : IRoleService
{
    public async Task<List<string?>> GetAllNameAsync()
    {
        var roles = await roleManager.Roles
                                .Select(r => r.Name)
                                .ToListAsync();
        return roles;
    }
                                     
    public async Task<List<RoleResponseDto>> GetAllRoleIncludeAsync()
    {
        var roles = await roleManager.Roles.ToListAsync();
        var result = new List<RoleResponseDto>();

        foreach (var role in roles)
        {
            // Get all users in this role
            var usersInRole = await userManager.GetUsersInRoleAsync(role.Name!);

            // Get permissions
            var permissions = await context.Set<IdentityRoleClaim<string>>()
                .Where(r => r.RoleId == role.Id && r.ClaimType == "Permission")
                .Select(r => r.ClaimValue!)
                .Distinct()
                .ToListAsync();

            // handle access level
            string accessLevel = permissions.Count switch
            {
                >= 20 => "High",
                >= 10 => "Medium",
                _ => "Low"
            };


            result.Add(new RoleResponseDto(
                Id: role.Id,
                RoleName: role.Name,
                Description: role.Description,
                AccessLevel: accessLevel,
                Users: usersInRole.Count,
                Permission: permissions,
                Created: DateTime.UtcNow
            ));
        }

        return result;
    }

    public async Task<Dictionary<string, List<string>>> GetLookupRolePermission()
    {
        var roles = await roleManager.Roles.ToListAsync();
        var rolePermissions = await roleManager.GetClaimsAsync(roles.FirstOrDefault(r => r.Name == "Admin"));
        var displayPermissions = new Dictionary<string, List<string>>();

        foreach (var rolePermission in rolePermissions)
        {
            var permission = rolePermission.Value.Split("::");

            if (permission.Length > 1)
            {
                var action = char.ToUpper(permission[1][0]) + permission[1][1..].ToLower();
                var displayPermission = $"{permission[0]} {action}";

                if (!displayPermissions.ContainsKey(permission[0]))
                {
                    displayPermissions[permission[0]] = new List<string>();
                }

                displayPermissions[permission[0]].Add(displayPermission);
            }
        }

        return displayPermissions;

    }


    public async Task<(bool status, string messageStatus)> CreateRoleAsync(RoleRequestCreateDto roleRequest)
    {
        // 1. Validate role name
        if (string.IsNullOrWhiteSpace(roleRequest.RoleName))
        {
            return (false, "Role name is required.");
        }

        // 2. Prevent creating Admin manually
        if (roleRequest.RoleName.Equals("Admin", StringComparison.OrdinalIgnoreCase))
        {
            return (false, "Cannot manually create Admin role. It is managed by system seeder.");
        }


        // 3. Check duplicate role
        var roleExist = await roleManager.FindByNameAsync(roleRequest.RoleName);

        if (roleExist != null)
        {
            return (false, "The role name already exists.");
        }


        // 4. Create role
        var role = new ApplicationRole(roleRequest.RoleName)
        {
            Description = string.IsNullOrWhiteSpace(roleRequest.Description)
                                ? "No description"
                                : roleRequest.Description
        };


        var createResult = await roleManager.CreateAsync(role);

        if (!createResult.Succeeded)
        {
            return (false, "Error occurred while creating role.");
        }


        // 5. Validate permissions
        var validPermissions = GetSystemPermissionsList();


        if (roleRequest.Permission != null && roleRequest.Permission.Any())
        {
            foreach (var permission in roleRequest.Permission)
            {
                var permissionKey = ConvertToPermissionKey(permission);
                // Only add valid permissions
                if (validPermissions.Contains(permissionKey))
                {
                    await roleManager.AddClaimAsync(
                        role,
                        new Claim("Permission", permissionKey)
                    );
                }
            }
        }


        return (true, "Role was created successfully.");
    }

    public async Task<(bool status, string messageStatus)> DeleteRoleAsync(string id)
    {
        // Find role by Id
        var role = await roleManager.FindByIdAsync(id);

        if (role == null)
        {
            return (false, "Role not found.");
        }

        // Prevent deleting system roles
        if (role.Name.Equals("Admin", StringComparison.OrdinalIgnoreCase))
        {
            return (false, "Cannot delete Admin role.");
        }

        // Delete role
        var result = await roleManager.DeleteAsync(role);

        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            return (false, $"Failed to delete role: {errors}");
        }

        return (true, "Role deleted successfully.");
    }

    public async Task<(bool status, RoleAndPermissionResponseDto data)>
    GetPermissionByRoleId(string id)
    {
        var role = await roleManager.FindByIdAsync(id);

        if (role == null)
        {
            return (false, new RoleAndPermissionResponseDto());
        }

        var claims = await roleManager.GetClaimsAsync(role);

        var permissions = claims
            .Where(c => c.Type == "Permission")
            .Select(c => c.Value)
            .ToList();

        var usersInRole = await userManager.GetUsersInRoleAsync(role.Name!);

        var response = new RoleAndPermissionResponseDto
        {
            Id = role.Id,
            Name = role.Name,
            Description = role.Description,
            //CreatedAt = role.CreatedAt.ToString("yyyy/MM/dd"), // if CreatedAt exists
            CreatedAt = "2010/10/10",
            Permissions = permissions,
            UserCount = usersInRole.Count()
        };

        return (true, response);
    }

    public async Task<(bool status, string messageStatus)> UpdateRole(RoleRequestUpdateDto role)
    {
        // Find role by Id
        var existRole = await roleManager.FindByIdAsync(role.Id);

        if (existRole == null)
        {
            return (false, "Role not found.");
        }

        // Prevent updating system Admin role
        if (existRole.Name?.Equals("Admin", StringComparison.OrdinalIgnoreCase) == true)
        {
            return (false, "Cannot update Admin role.");
        }

        // -----------------------------------------
        // Update basic role information
        // -----------------------------------------

        existRole.Name = role.RoleName;
        existRole.Description = string.IsNullOrWhiteSpace(role.Description)
                                ? "No description"
                                : role.Description;
        // existRole.NormalizedName = role.RoleName.ToUpperInvariant(); // Removed: UpdateAsync handles this automatically


        var updateResult = await roleManager.UpdateAsync(existRole);

        if (!updateResult.Succeeded)
        {
            var errors = string.Join(", ", updateResult.Errors.Select(e => e.Description));
            return (false, errors);
        }

        // -----------------------------------------
        // Get existing permission claims
        // -----------------------------------------

        var existingClaims = await roleManager.GetClaimsAsync(existRole);

        var existingPermissions = existingClaims
            .Where(c => c.Type == "Permission")
            .Select(c => c.Value)
            .ToList();

        // -----------------------------------------
        // Get new permissions from frontend
        // -----------------------------------------
        var validPermissions = GetSystemPermissionsList();

        // APPLIED FIX: Safely handles null lists and null string values inside the list
        // APPLIED FIX: Uses StringComparison.OrdinalIgnoreCase so "role::read" matches "Role::Read"
        var newPermissions = (role.Permission ?? Enumerable.Empty<string>())
            .Select(ConvertToPermissionKey)
            .Where(permission => !string.IsNullOrEmpty(permission) &&
                   validPermissions.Any(v => v.Equals(permission, StringComparison.OrdinalIgnoreCase)))
            .Distinct()
            .ToList();

        // -----------------------------------------
        // Remove unchecked permissions
        // -----------------------------------------

        foreach (var claim in existingClaims.Where(c => c.Type == "Permission"))
        {
            if (!newPermissions.Contains(claim.Value))
            {
                var removeResult = await roleManager.RemoveClaimAsync(existRole, claim);

                if (!removeResult.Succeeded)
                {
                    var errors = string.Join(", ", removeResult.Errors.Select(e => e.Description));
                    return (false, errors);
                }
            }
        }

        // -----------------------------------------
        // Add newly selected permissions
        // -----------------------------------------

        foreach (var permission in newPermissions)
        {
            if (!existingPermissions.Contains(permission))
            {
                var addResult = await roleManager.AddClaimAsync(existRole, new Claim("Permission", permission));

                if (!addResult.Succeeded)
                {
                    var errors = string.Join(", ", addResult.Errors.Select(e => e.Description));
                    return (false, errors);
                }
            }
        }

        return (true, "Role updated successfully.");
    }
    private string ConvertToPermissionKey(string displayPermission)
    {
        var parts = displayPermission.Split(" ");

        if (parts.Length < 2)
            return displayPermission;

        var module = parts[0].ToLower();
        var action = parts[1].ToLower();

        return $"{module}::{action}";
    }

    private List<string> GetSystemPermissionsList()
    {
        var permissions = new List<string>();
        var nestedClasses = typeof(Permissions).GetNestedTypes();

        foreach (var c in nestedClasses)
        {
            var fields = c.GetFields(System.Reflection.BindingFlags.Public |
                                     System.Reflection.BindingFlags.Static |
                                     System.Reflection.BindingFlags.FlattenHierarchy);

            foreach (var f in fields)
            {
                if (f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
                {
                    var val = f.GetValue(null)?.ToString();
                    if (!string.IsNullOrEmpty(val)) permissions.Add(val);
                }
            }
        }
        return permissions;

    }

    public async Task<byte[]> ExportRoleData(RoleManagementRequestExportDto pagination)
    {
        var roleData = await GetAllRoleIncludeAsync();
        var roleQueryable = roleData.AsQueryable();

        var rolePagenation = roleQueryable
            .ToPagedResultAsync(pagination.PageNumber, pagination.Count);

        var itemsToExport = rolePagenation.Items;

        var properties = itemsToExport.FirstOrDefault()?.GetType().GetProperties()
                         ?? typeof(RoleResponseDto).GetProperties();

        using (var workbook = new XLWorkbook())
        {
            var worksheet = workbook.Worksheets.Add("Roles");

            // --- Create Header Row ---
            for (int i = 0; i < properties.Length; i++)
            {
                var cell = worksheet.Cell(1, i + 1);
                cell.Value = properties[i].Name;

                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = XLColor.Teal;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cell.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
            }

            // --- Insert Data Rows ---
            int currentRow = 2;
            foreach (var item in itemsToExport)
            {
                for (int col = 0; col < properties.Length; col++)
                {
                    var value = properties[col].GetValue(item);
                    var cell = worksheet.Cell(currentRow, col + 1);

                    string displayValue = string.Empty;

                    if (value != null)
                    {
                        // If the property is a List/Collection (like Permissions), join them with commas.
                        // We also ensure it's not a regular string (since string is technically a collection of characters).
                        if (value is System.Collections.IEnumerable enumerableValue && value is not string)
                        {
                            var stringList = new List<string>();
                            foreach (var enumItem in enumerableValue)
                            {
                                if (enumItem != null)
                                {
                                    stringList.Add(enumItem.ToString());
                                }
                            }
                            displayValue = string.Join(", ", stringList);
                        }
                        else
                        {
                            // Normal properties (Id, Name, Date, etc.)
                            displayValue = value.ToString();
                        }
                    }

                    cell.Value = displayValue;
                    cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                }
                currentRow++;
            }

            // Adjust column widths automatically
            worksheet.Columns().AdjustToContents();

            using (var stream = new MemoryStream())
            {
                workbook.SaveAs(stream);
                return stream.ToArray();
            }
        }
    }

}