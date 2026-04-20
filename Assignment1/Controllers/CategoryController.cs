using Assignment1.dto;
using Assignment1.dto.request;
using Assignment1.dto.response;
using Assignment1.Mapper;
using Assignment1.Models;
using Assignment1.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Assignment1.Controllers
{
    [Route("api/category")]
    [ApiController]
    [Authorize] // yêu cầu login cho mọi action trong controller này
    public class CategoryController : ControllerBase
    {
        private readonly ICategoryService _categoryService;

        public CategoryController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        // ✅ Nếu muốn đúng spec "Category management (Staff only)" thì giới hạn Staff/Admin luôn.
        // Nếu bạn muốn Lecturer đọc được category thì đổi thành "Staff,Lecturer,Admin"
        [HttpGet]
        [Authorize(Roles = "Staff,Admin")]
        public async Task<ActionResult<ApiResponse<List<CategoryResponseDto>>>> GetCategoories()
        {
            List<Category> categories = await _categoryService.GetCategoriesAsync();

            return Ok(new ApiResponse<List<CategoryResponseDto>>
            {
                Success = true,
                Message = "Get categories success",
                Data = categories.Select(CategoryMapHelper.CategoryResponseDtoFromOrigin).ToList()
            });
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "Staff,Admin")]
        public async Task<ActionResult<ApiResponse<CategoryDetailResponseDto>>> GetDetail([FromRoute] int id)
        {
            Category category = await _categoryService.GetCategoryByIdAsync(id);

            return Ok(new ApiResponse<CategoryDetailResponseDto>
            {
                Success = true,
                Message = "Get detail category success",
                Data = CategoryMapHelper.DetailFromOrigin(category)
            });
        }

        // ✅ CRUD chỉ Staff/Admin
        [HttpPost]
        [Authorize(Roles = "Staff,Admin")]
        public async Task<ActionResult<ApiResponse<Category>>> CreateCategory([FromBody] CategoryCreateRequestDto requestDto)
        {
            Category category = CategoryMapHelper.OriginFromCreateRequest(requestDto);
            await _categoryService.AddCategoryAysnc(category);

            return Ok(new ApiResponse<Category>
            {
                Message = "Create Category success",
                Success = true,
                Data = category
            });
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Staff,Admin")]
        public async Task<ActionResult<ApiResponse<Category>>> UpdateCategory([FromBody] UpdateCategoryRequestDto requestDto, [FromRoute] int id)
        {
            Category category = await _categoryService.GetCategoryByIdAsync(id);
            CategoryMapHelper.MapUpdateToOrigin(requestDto, category);
            await _categoryService.UpdateAsync(category);

            return Ok(new ApiResponse<Category>
            {
                Success = true,
                Message = "Update category success",
                Data = category
            });
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Staff,Admin")]
        public async Task<ActionResult<ApiResponse<object>>> Delete([FromRoute] int id)
        {
            await _categoryService.DeleteCategoryAsync(id);

            return Ok(new ApiResponse<object>
            {
                Success = true,
                Message = "Delete category success"
            });
        }
    }
}
