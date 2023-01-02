using _3DTrackingProducts.Api.Controllers;
using _3DTrackingProducts.Api.Core;
using AutoMapper;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FakeItEasy;
using _3DTrackingProducts.Api.Persistence.Repositories;
using _3DTrackingProducts.Api.Core.Repositories;
using _3DTrackingProducts.Api.Persistence;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using _3DTrackingProducts.Api.Models;
using _3DTrackingProducts.Api.Resources;

namespace _3DTrackingProductsTests.Controllers
{
    public class TagControllerTests
    {
        private ILogger<TagController> _logger;
        private UnitOfWork _unitOfWork;
        private IMapper _mapper;
        private TagController _tagController;

        public TagControllerTests()
        {
            _logger = A.Fake<ILogger<TagController>>();
            _mapper = A.Fake<IMapper>();
            _unitOfWork = A.Fake<UnitOfWork>();

            _unitOfWork.Tags = A.Fake<ITagRepository>();
            _unitOfWork.CategoryRepository = A.Fake<ICategoryRepository>();
            _unitOfWork.Logs = A.Fake<ILogRepository>();
            _unitOfWork.TagPositions = A.Fake<ITagPositionRepository>();

            _tagController = new TagController(_logger,_unitOfWork, _mapper);
        }

        [Fact]
        public async Task GetAllTags_returnsOkAsync()
        {
            List<Tag> tags = A.Fake<List<Tag>>();

            A.CallTo(() => _unitOfWork.Tags.GetAllTags()).Returns(tags);

            var result = await _tagController.GetAllTags();

            result.Should().BeOfType<OkObjectResult>();
        }

        [Fact]
        public async Task GetTag_returnsOkAsync()
        {
            string epc = "EPC";
            Tag tag = A.Fake<Tag>();

            A.CallTo(() => _unitOfWork.Tags.GetTagWithEPC(A<string>._)).Returns(tag);

            var result = await _tagController.GetTag(epc);

            result.Should().BeOfType<OkObjectResult>();
        }

        [Fact]
        public async Task GetTag_returnsBadRequest_WhenEPCEmpty()
        {
            string epc = "";        

            var result = await _tagController.GetTag(epc);

            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task GetTag_returnsBadRequest_WhenEPCNull()
        {
            string? epc = null;

            var result = await _tagController.GetTag(epc);

            result.Should().BeOfType<BadRequestObjectResult>();
        }

        [Fact]
        public async Task GetTag_returnsNotFound_WhenTagWithEPCDoesntExist()
        {
            string epc = "EPC";
            Tag? tag = null;

            A.CallTo(() => _unitOfWork.Tags.GetTagWithEPC(A<string>._)).Returns(tag);

            var result = await _tagController.GetTag(epc);

            result.Should().BeOfType<NotFoundObjectResult>();
        }

        [Fact]
        public async Task AddTag_returnsCreatedAtAction()
        {
            TagResource tagResource = new TagResource();
            Tag tagToAdd = A.Fake<Tag>();
            Tag? tag = null;
            Category category = A.Fake<Category>();

            A.CallTo(() => _mapper.Map<TagResource, Tag>(A<TagResource>._)).Returns(tagToAdd);
            A.CallTo(() => _unitOfWork.Tags.GetTagWithEPC(A<string>._)).Returns(tag);
            A.CallTo(() => _unitOfWork.CategoryRepository.GetByIdAsync(A<int>._)).Returns(category);
            A.CallTo(() => _unitOfWork.Tags.AddTag(A<Tag>._)).Returns(true);

            var result = await _tagController.AddTag(tagResource);

            result.Should().BeOfType<CreatedAtActionResult>();
        }

        [Fact]
        public async Task AddTag_returnsConflict_WhenTagWithEPCFound()
        {
            TagResource tagResource = new TagResource();
            Tag tagToAdd = A.Fake<Tag>();
            Tag? tag = A.Fake<Tag>();
            Category category = A.Fake<Category>();

            A.CallTo(() => _mapper.Map<TagResource, Tag>(A<TagResource>._)).Returns(tagToAdd);
            A.CallTo(() => _unitOfWork.Tags.GetTagWithEPC(A<string>._)).Returns(tag);

            var result = await _tagController.AddTag(tagResource);

            result.Should().BeOfType<ConflictObjectResult>();
        }

        [Fact]
        public async Task AddTag_returnsNotFound_WhenCategoryDoesntExist()
        {
            TagResource tagResource = new TagResource();
            Tag tagToAdd = A.Fake<Tag>();
            Tag? tag = null;
            Category? category = null;

            A.CallTo(() => _mapper.Map<TagResource, Tag>(A<TagResource>._)).Returns(tagToAdd);
            A.CallTo(() => _unitOfWork.Tags.GetTagWithEPC(A<string>._)).Returns(tag);
            A.CallTo(() => _unitOfWork.CategoryRepository.GetByIdAsync(A<int>._)).Returns(category);

            var result = await _tagController.AddTag(tagResource);

            result.Should().BeOfType<NotFoundObjectResult>();
        }

        [Fact]
        public async Task AddTag_returnsStatusCode500_WhenCategoryWasntAdded()
        {
            TagResource tagResource = new TagResource();
            Tag tagToAdd = A.Fake<Tag>();
            Tag? tag = null;
            Category category = A.Fake<Category>();

            A.CallTo(() => _mapper.Map<TagResource, Tag>(A<TagResource>._)).Returns(tagToAdd);
            A.CallTo(() => _unitOfWork.Tags.GetTagWithEPC(A<string>._)).Returns(tag);
            A.CallTo(() => _unitOfWork.CategoryRepository.GetByIdAsync(A<int>._)).Returns(category);
            A.CallTo(() => _unitOfWork.Tags.AddTag(A<Tag>._)).Returns(false);

            var result = await _tagController.AddTag(tagResource);
            var resultAction = result as ObjectResult;

            resultAction.Should().NotBeNull();
            resultAction.StatusCode.Should().Be(500);
        }

        [Fact]
        public async Task DeleteTag_returnsNoContent()
        {
            string epc = "EPC";
            Tag? tag = A.Fake<Tag>();
            Category category = A.Fake<Category>();

            A.CallTo(() => _unitOfWork.Tags.GetTagWithEPC(A<string>._)).Returns(tag);
            A.CallTo(() => _unitOfWork.Logs.DeleteLogsFromTagWithEPC(epc)).Returns(true);
            A.CallTo(() => _unitOfWork.TagPositions.DeleteTagPositionsFromTagWithEPC(epc)).Returns(true);
            A.CallTo(() => _unitOfWork.Tags.DeleteTag(A<string>._)).Returns(true);

            var result = await _tagController.DeleteTag(epc);
            
            result.Should().BeAssignableTo<NoContentResult>();
        }

        [Fact]
        public async Task DeleteTag_returnsBadRequest_WhenEPCEmpty()
        {
            string epc = "";
            
            var result = await _tagController.DeleteTag(epc);

            result.Should().BeAssignableTo<BadRequestObjectResult>();
        }

        [Fact]
        public async Task DeleteTag_returnsBadRequest_WhenEPCNull()
        {
            string? epc = null;

            var result = await _tagController.DeleteTag(epc);

            result.Should().BeAssignableTo<BadRequestObjectResult>();
        }

        [Fact]
        public async Task DeleteTag_returnsNotFound_WhenTagWithEPCDooesntExist()
        {
            string epc = "EPC";
            Tag? tag = null;
            Category category = A.Fake<Category>();

            A.CallTo(() => _unitOfWork.Tags.GetTagWithEPC(A<string>._)).Returns(tag);

            var result = await _tagController.DeleteTag(epc);

            result.Should().BeAssignableTo<NotFoundObjectResult>();
        }

        [Fact]
        public async Task DeleteTag_returnsStatus500_WhenDeleteLogsWasNotDone()
        {
            string epc = "EPC";
            Tag? tag = A.Fake<Tag>();
            Category category = A.Fake<Category>();

            A.CallTo(() => _unitOfWork.Tags.GetTagWithEPC(A<string>._)).Returns(tag);
            A.CallTo(() => _unitOfWork.Logs.DeleteLogsFromTagWithEPC(epc)).Returns(false);

            var result = await _tagController.DeleteTag(epc);
            var resultAction = result as ObjectResult;

            resultAction.Should().NotBeNull();
            resultAction.StatusCode.Should().Be(500);
        }

        [Fact]
        public async Task DeleteTag_returnsStatus500_WhenDeleteTagPositionsWasNotDone()
        {
            string epc = "EPC";
            Tag? tag = A.Fake<Tag>();
            Category category = A.Fake<Category>();

            A.CallTo(() => _unitOfWork.Tags.GetTagWithEPC(A<string>._)).Returns(tag);
            A.CallTo(() => _unitOfWork.Logs.DeleteLogsFromTagWithEPC(epc)).Returns(true);
            A.CallTo(() => _unitOfWork.TagPositions.DeleteTagPositionsFromTagWithEPC(epc)).Returns(false);

            var result = await _tagController.DeleteTag(epc);
            var resultAction = result as ObjectResult;

            resultAction.Should().NotBeNull();
            resultAction.StatusCode.Should().Be(500);
        }

        [Fact]
        public async Task DeleteTag_returnsStatus500_WhenDeleteTagWasNotDone()
        {
            string epc = "EPC";
            Tag? tag = A.Fake<Tag>();
            Category category = A.Fake<Category>();

            A.CallTo(() => _unitOfWork.Tags.GetTagWithEPC(A<string>._)).Returns(tag);
            A.CallTo(() => _unitOfWork.Logs.DeleteLogsFromTagWithEPC(epc)).Returns(true);
            A.CallTo(() => _unitOfWork.TagPositions.DeleteTagPositionsFromTagWithEPC(epc)).Returns(true);
            A.CallTo(() => _unitOfWork.Tags.DeleteTag(A<string>._)).Returns(false);

            var result = await _tagController.DeleteTag(epc);
            var resultAction = result as ObjectResult;

            resultAction.Should().NotBeNull();
            resultAction.StatusCode.Should().Be(500);
        }

    }
}
