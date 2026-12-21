using src.DTO.CategoryDto;
using src.Models.Ecommerce;
using src.Repositories.ProductCategoryRepositories;

namespace src.Services.CategoriesService;

public class CategoryService(
    IProductCategoryRepository productCategoryRepository) : ICategoryService // Injected IWebHostEnvironment
{

    public async Task<List<CategoryResponseDto>> GetCategoryListingAsync()
    {
        var categories = await productCategoryRepository.GetAllAsync();
        var categoriesResponse = new List<CategoryResponseDto>();

        foreach (var category in categories)
        {

            var categoryResponse = new CategoryResponseDto()
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description
            };
            categoriesResponse.Add(categoryResponse);
        }
        return categoriesResponse;
    }

    public async Task<bool> CreateCategoryData(CategoryRequestCreateDto request)
    {
        var categoryExist = await productCategoryRepository.GetByNameAsync(request.Name);
        if (categoryExist != null) return false;
        Category category = new Category()
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description
        };
        await productCategoryRepository.CreateAsync(category);
        await productCategoryRepository.SaveAsync();
        return true;
    }

    public async Task<bool> UpdateCategoryData(CategoryRequestUpdateDto request)
    {
        var category = await productCategoryRepository.GetByIdAsync(request.Id);
        if (category == null) return false;
        category.Name = request.Name;
        category.Description = request.Description;

        await productCategoryRepository.UpdateAsync(category);
        await productCategoryRepository.SaveAsync();

        return true;
    }

    public async Task<bool> DeleteCategoryData(Guid id)
    {
        var category = await productCategoryRepository.GetByIdAsync(id);
        if (category == null) return false;

        var result = await productCategoryRepository.DeleteAsync(id);
        await productCategoryRepository.SaveAsync();

        return result;
    }
}