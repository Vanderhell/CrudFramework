using System;
using System.Collections.Generic;
using System.Reflection;
using CrudFramework.Core.Metadata;
using CrudFramework.Core.Results;
using Xunit;

namespace CrudFramework.Tests.SqlBuilderTests
{
    public class ValidationMetadataTests
    {
        private class TestEntity
        {
            public int Id { get; set; }
            public string? Name { get; set; }
            public int Age { get; set; }
        }

        [Fact]
        public void AttrMeta_CanStorMaxLenConstraint()
        {
            // Arrange
            var attr = new AttrMeta
            {
                Column = "Name",
                Property = typeof(TestEntity).GetProperty("Name"),
                ClrType = typeof(string),
                MaxLen = 50
            };

            // Act
            var maxLen = attr.MaxLen;

            // Assert
            Assert.Equal(50, maxLen);
        }

        [Fact]
        public void AttrMeta_CanStoreMinLenConstraint()
        {
            // Arrange
            var attr = new AttrMeta
            {
                Column = "Name",
                Property = typeof(TestEntity).GetProperty("Name"),
                ClrType = typeof(string),
                MinLen = 2
            };

            // Act
            var minLen = attr.MinLen;

            // Assert
            Assert.Equal(2, minLen);
        }

        [Fact]
        public void AttrMeta_CanStoreMinConstraint()
        {
            // Arrange
            var attr = new AttrMeta
            {
                Column = "Age",
                Property = typeof(TestEntity).GetProperty("Age"),
                ClrType = typeof(int),
                Min = 0
            };

            // Act
            var min = attr.Min;

            // Assert
            Assert.Equal(0, min);
        }

        [Fact]
        public void AttrMeta_CanStoreMaxConstraint()
        {
            // Arrange
            var attr = new AttrMeta
            {
                Column = "Age",
                Property = typeof(TestEntity).GetProperty("Age"),
                ClrType = typeof(int),
                Max = 120
            };

            // Act
            var max = attr.Max;

            // Assert
            Assert.Equal(120, max);
        }

        [Fact]
        public void AttrMeta_CanStoreRequiredConstraint()
        {
            // Arrange
            var attr = new AttrMeta
            {
                Column = "Name",
                Property = typeof(TestEntity).GetProperty("Name"),
                ClrType = typeof(string),
                Required = true
            };

            // Act
            var required = attr.Required;

            // Assert
            Assert.True(required);
        }

        [Fact]
        public void AttrMeta_CanStoreReadOnlyFlag()
        {
            // Arrange
            var attr = new AttrMeta
            {
                Column = "Id",
                Property = typeof(TestEntity).GetProperty("Id"),
                ClrType = typeof(int),
                ReadOnly = true
            };

            // Act
            var readOnly = attr.ReadOnly;

            // Assert
            Assert.True(readOnly);
        }

        [Fact]
        public void ValidationIssue_StoresPathCodeAndMessage()
        {
            // Arrange
            var issue = new ValidationIssue("Name", "MAX_LEN", "Name must not exceed 50 characters");

            // Act & Assert
            Assert.Equal("Name", issue.Path);
            Assert.Equal("MAX_LEN", issue.Code);
            Assert.Equal("Name must not exceed 50 characters", issue.Message);
        }

        [Fact]
        public void ValidationIssue_CanCreateMultipleInstances()
        {
            // Arrange
            var issue1 = new ValidationIssue("Name", "REQUIRED", "Name is required");
            var issue2 = new ValidationIssue("Age", "MIN", "Age must be at least 0");

            // Act & Assert
            Assert.NotEqual(issue1, issue2);
            Assert.Equal("Name", issue1.Path);
            Assert.Equal("Age", issue2.Path);
        }

        [Fact]
        public void SaveResult_CanStoreValidationErrors()
        {
            // Arrange
            var errors = new List<ValidationIssue>
            {
                new ValidationIssue("Name", "REQUIRED", "Name is required"),
                new ValidationIssue("Age", "MIN", "Age must be at least 0")
            };

            var saveResult = new SaveResult<TestEntity>
            {
                Ok = false,
                Code = "VALIDATION",
                Errors = errors.AsReadOnly()
            };

            // Act & Assert
            Assert.False(saveResult.Ok);
            Assert.Equal("VALIDATION", saveResult.Code);
            Assert.Equal(2, saveResult.Errors.Count);
            Assert.Equal("Name", saveResult.Errors[0].Path);
            Assert.Equal("Age", saveResult.Errors[1].Path);
        }

        [Fact]
        public void SaveResult_CanIndicateWasCreated()
        {
            // Arrange
            var saveResult = new SaveResult<TestEntity>
            {
                Ok = true,
                Entity = new TestEntity { Id = 1, Name = "Test" },
                WasCreated = true,
                Errors = new List<ValidationIssue>().AsReadOnly()
            };

            // Act & Assert
            Assert.True(saveResult.Ok);
            Assert.True(saveResult.WasCreated);
            Assert.Equal(1, saveResult.Entity.Id);
        }

        [Fact]
        public void SaveResult_CanIndicateWasUpdated()
        {
            // Arrange
            var saveResult = new SaveResult<TestEntity>
            {
                Ok = true,
                Entity = new TestEntity { Id = 1, Name = "Updated" },
                WasCreated = false,
                Errors = new List<ValidationIssue>().AsReadOnly()
            };

            // Act & Assert
            Assert.True(saveResult.Ok);
            Assert.False(saveResult.WasCreated);
            Assert.Equal(1, saveResult.Entity.Id);
        }

        [Fact]
        public void EntityMeta_CanStorValidationConstraintsOnMultipleAttrs()
        {
            // Arrange
            var nameAttr = new AttrMeta
            {
                Column = "Name",
                Property = typeof(TestEntity).GetProperty("Name"),
                ClrType = typeof(string),
                Required = true,
                MinLen = 2,
                MaxLen = 50
            };

            var ageAttr = new AttrMeta
            {
                Column = "Age",
                Property = typeof(TestEntity).GetProperty("Age"),
                ClrType = typeof(int),
                Min = 0,
                Max = 120
            };

            var meta = new EntityMeta
            {
                ClrType = typeof(TestEntity),
                Table = "TestEntities",
                Key = new AttrMeta
                {
                    Column = "Id",
                    Property = typeof(TestEntity).GetProperty("Id"),
                    ClrType = typeof(int)
                },
                Attrs = new List<AttrMeta> { nameAttr, ageAttr },
                Relations = new List<RelationMeta>()
            };

            // Act & Assert
            Assert.NotNull(meta);
            Assert.Equal(2, meta.Attrs.Count);
            Assert.True(meta.Attrs[0].Required);
            Assert.Equal(2, meta.Attrs[0].MinLen);
            Assert.Equal(50, meta.Attrs[0].MaxLen);
            Assert.Equal(0, meta.Attrs[1].Min);
            Assert.Equal(120, meta.Attrs[1].Max);
        }
    }
}
