# Summary

|||
|:---|:---|
| Generated on: | 30/10/2026 - 23:08:02 |
| Coverage date: | 30/10/2026 - 22:49:13 |
| Parser: | Cobertura |
| Assemblies: | 5 |
| Classes: | 207 |
| Files: | 106 |
| **Line coverage:** | 56.5% (3461 of 6118) |
| Covered lines: | 3461 |
| Uncovered lines: | 2657 |
| Coverable lines: | 6118 |
| Total lines: | 9662 |
| **Branch coverage:** | 47.3% (1240 of 2620) |
| Covered branches: | 1240 |
| Total branches: | 2620 |
| **Method coverage:** | [Feature is only available for sponsors](https://reportgenerator.io/pro) |

# Risk Hotspots

| **Assembly** | **Class** | **Method** | **Crap Score** | **Cyclomatic complexity** |
|:---|:---|:---|---:|---:|
| Content.API | Content.API.Middlewares.ExceptionHandlingMiddleware | Invoke() | 5658 | 138 || Content.Infrastructure | Content.Infrastructure.Messaging.IntegrationEventHandler | HandleAsync() | 4692 | 68 || Content.Infrastructure | Content.Infrastructure.Persistence.Repositories.CourseReviewRepository | ListAsync() | 1056 | 32 || FHub.Messaging | FHub.Messaging.KafkaService<T> | Consume() | 930 | 30 || Content.Application | Content.Application.Features.Commands.Answers.AnswerCommandHandlers | Handle() | 702 | 26 || Content.Infrastructure | Content.Infrastructure.Persistence.Repositories.QuestionRepository | ListQuestionsAsync() | 702 | 26 || Content.Infrastructure | Content.Infrastructure.Storage.CloudflareR2StorageService | .ctor(...) | 600 | 24 || Content.Application | Content.Application.Validators.StudyMaterials.StudyMaterialTextRules | ValidateFileMagicBytes(...) | 523 | 140 || Content.Application | Content.Application.Validators.Answers.AnswerTextRules | IsQuestionTitleValid(...) | 420 | 20 || Content.Infrastructure | Content.Infrastructure.Persistence.Repositories.StudyMaterialRepository | ListAsync() | 420 | 20 || Content.Application | Content.Application.Validators.Articles.GetAlumniArticlesValidator | .ctor() | 342 | 18 || Content.Infrastructure | Content.Infrastructure.Persistence.Repositories.ArticleRepository | ListAsync() | 342 | 18 || Content.Infrastructure | Content.Infrastructure.Persistence.Repositories.WorkflowRepository | SaveAsync() | 342 | 18 || FHub.Messaging | FHub.Messaging.EventStore | Bootstrap() | 342 | 18 || FHub.Messaging | FHub.Messaging.KafkaService<T> | Publish() | 342 | 18 || FHub.Messaging | FHub.Messaging.ProjectionStore | Apply() | 342 | 18 || Content.Application | Content.Application.Features.Handlers.Articles.AlumniArticleHandlers | Handle() | 272 | 16 || Content.Infrastructure | Content.Infrastructure.Persistence.Repositories.WorkflowRepository | ListAsync() | 272 | 16 || Content.Application | Content.Application.Validators.Workflows.WorkflowTextRules | AreStepsValid(...) | 271 | 60 || Content.Application | Content.Application.Features.Queries.Answers.AnswerQueryHandlers | Handle() | 210 | 14 || FHub.Messaging | FHub.Messaging.EventStore | Snapshot() | 210 | 14 || FHub.Messaging | FHub.Messaging.IntegrationDbContext | SaveChangesAsync() | 210 | 14 || Content.API | Content.API.Controllers.AlumniKnowledgeController | RequiredVersion() | 156 | 12 || Content.API | Content.API.Controllers.NewsController | RequiredVersion() | 156 | 12 || Content.Infrastructure | Content.Infrastructure.Persistence.Repositories.SeriesRepository | ListAsync() | 156 | 12 || FHub.Messaging | FHub.Messaging.IntegrationEvent | get_DeletedAt() | 156 | 12 || Content.API | Content.API.Controllers.MediaController | Upload() | 117 | 64 || Content.Application | Content.Application.Features.Handlers.Articles.AlumniArticleHandlers | Handle() | 110 | 10 || Content.Application | Content.Application.Features.Queries.Answers.AnswerQueryHandlers | Handle() | 110 | 10 || Content.Application | Content.Application.Features.Queries.Answers.AnswerQueryHandlers | Handle() | 110 | 10 || Content.Infrastructure | Content.Infrastructure.Persistence.Repositories.ArticleRepository | SaveAsync() | 110 | 10 || Content.Infrastructure | Content.Infrastructure.Persistence.Repositories.CourseReviewRepository | SaveAsync() | 110 | 10 || Content.Infrastructure | Content.Infrastructure.Persistence.Repositories.QuestionRepository | SaveQuestionAsync() | 110 | 10 || Content.Infrastructure | Content.Infrastructure.Persistence.Repositories.StudyMaterialRepository | SaveAsync() | 110 | 10 || Content.Infrastructure | Content.Infrastructure.Storage.CloudflareR2StorageService | UploadAsync() | 110 | 10 || FHub.Messaging | FHub.Messaging.EventStore | Initialize() | 110 | 10 || Content.Infrastructure | Content.Infrastructure.Storage.StoragePathResolver | GenerateStorageKey(...) | 90 | 88 || Content.Application | Content.Application.Validators.Articles.AlumniArticleTextRules | IsSummaryValid(...) | 74 | 18 || Content.Application | Content.Application.Validators.Workflows.GetWorkflowsListValidator | .ctor() | 72 | 8 || Content.Infrastructure | Content.Infrastructure.Persistence.Repositories.QuestionRepository | MapComment(...) | 72 | 8 || FHub.Messaging | FHub.Messaging.IntegrationDbContext | EnqueueCommand() | 72 | 8 || Content.Application | Content.Application.Features.Commands.Answers.AnswerCommandHandlers | Handle() | 52 | 36 || Content.Application | Content.Application.Features.Commands.Workflows.WorkflowCommandHandlers | Handle() | 47 | 44 || Content.Application | Content.Application.Features.Commands.Questions.CommentCommandHandlers | Handle() | 46 | 28 || Content.Application | Content.Application.Features.Handlers.Articles.AlumniArticleHandlers | Find() | 42 | 6 || Content.Application | Content.Application.Features.Handlers.Articles.AlumniArticleHandlers | Handle() | 42 | 6 || FHub.Messaging | FHub.Messaging.EventStore | ExportedTables(...) | 42 | 6 || FHub.Messaging | FHub.Messaging.IntegrationEvent | get_Active() | 42 | 6 || FHub.Messaging | FHub.Messaging.Sql | Execute() | 42 | 6 || FHub.Messaging | FHub.Messaging.Sql | Scalar() | 42 | 6 || Content.Application | Content.Application.Features.Commands.Answers.AnswerCommandHandlers | Handle() | 39 | 14 || Content.Application | Content.Application.Features.Commands.Questions.CommentCommandHandlers | Handle() | 39 | 16 || Content.Application | Content.Application.Validators.Articles.AlumniArticleTextRules | BeValidHttpUrl(...) | 36 | 36 || Content.Application | Content.Application.Validators.Workflows.WorkflowTextRules | BeValidHttpUrl(...) | 36 | 36 || Content.Application | Content.Application.Features.Commands.Questions.QuestionCommandHandlers | Handle() | 33 | 22 || Content.Application | Content.Application.Validators.Answers.AnswerTextRules | NotContainInvisibleOrUnpairedSurrogates(...) | 33 | 24 || Content.Application | Content.Application.Features.Commands.Questions.AnswerCommandHandlers | Handle() | 31 | 16 || Content.Application | Content.Application.Features.Commands.Workflows.WorkflowCommandHandlers | Handle() | 28 | 28 || Content.Application | Content.Application.Validators.StudyMaterials.StudyMaterialTextRules | BeValidHttpUrl(...) | 28 | 28 || Content.Application | Content.Application.Features.Commands.Answers.AnswerCommandHandlers | Handle() | 24 | 24 || Content.Application | Content.Application.Features.Handlers.Articles.AlumniArticleHandlers | Apply(...) | 22 | 22 || Content.Application | Content.Application.Features.Commands.Articles.ArticleHandlers | Apply(...) | 20 | 20 || Content.Application | Content.Application.Features.Handlers.News.NewsHandlers | Apply(...) | 20 | 20 || Content.Application | Content.Application.Validators.Articles.ArticleRequestValidator | .ctor() | 20 | 20 || Content.API | Content.API.Configurations.EnvLoader | LoadFile(...) | 18 | 18 || Content.Application | Content.Application.Features.Commands.StudyMaterials.StudyMaterialCommandHandlers | Handle() | 18 | 18 || Content.Application | Content.Application.Features.Handlers.Articles.AlumniArticleHandlers | ValidatePayload(...) | 24 | 18 || Content.Application | Content.Application.Features.Queries.StudyMaterials.StudyMaterialQueryHandlers | Handle() | 19 | 18 || Content.Application | Content.Application.Validators.Articles.AlumniArticleTextRules | IsTitleValid(...) | 18 | 18 || Content.Application | Content.Application.Validators.Workflows.WorkflowTextRules | IsTitleValid(...) | 18 | 18 || Content.Application | Content.Application.Validators.Workflows.WorkflowTextRules | IsSummaryValid(...) | 20 | 18 || Content.API | Content.API.Configurations.DependencyInjection | AddInfrastructureServices(...) | 23 | 16 || Content.Application | Content.Application.Features.Commands.Questions.QuestionCommandHandlers | MapDetail(...) | 16 | 16 || Content.Application | Content.Application.Features.Commands.Series.SeriesCommandHandlers | Handle() | 16 | 16 || Content.Application | Content.Application.Features.Commands.Series.SeriesCommandHandlers | Handle() | 16 | 16 || Content.Application | Content.Application.Validators.Answers.AnswerTextRules | IsAnswerBodyValid(...) | 16 | 16 || Content.Application | Content.Application.Validators.StudyMaterials.StudyMaterialTextRules | NotContainInvisibleOrInvalidCharacters(...) | 21 | 16 |
# Coverage

| **Name** | **Covered** | **Uncovered** | **Coverable** | **Total** | **Line coverage** | **Covered** | **Total** | **Branch coverage** |
|:---|---:|---:|---:|---:|---:|---:|---:|---:|
| **Content.API** | **380** | **267** | **647** | **1636** | **58.7%** | **149** | **352** | **42.3%** |
| Content.API.Configurations.DependencyInjection | 34 | 11 | 45 | 72 | 75.5% | 3 | 16 | 18.7% |
| Content.API.Configurations.EnvLoader | 38 | 1 | 39 | 53 | 97.4% | 21 | 22 | 95.4% |
| Content.API.Controllers.AlumniKnowledgeController | 21 | 68 | 89 | 358 | 23.5% | 2 | 16 | 12.5% |
| Content.API.Controllers.ArticlesController | 35 | 1 | 36 | 74 | 97.2% | 14 | 16 | 87.5% |
| Content.API.Controllers.CommentsController | 25 | 0 | 25 | 60 | 100% | 5 | 10 | 50% |
| Content.API.Controllers.ContentController | 0 | 3 | 3 | 14 | 0% | 0 | 0 |  |
| Content.API.Controllers.CourseReviewsController | 41 | 0 | 41 | 93 | 100% | 7 | 10 | 70% |
| Content.API.Controllers.MediaController | 46 | 13 | 59 | 108 | 77.9% | 30 | 76 | 39.4% |
| Content.API.Controllers.NewsController | 0 | 35 | 35 | 82 | 0% | 0 | 20 | 0% |
| Content.API.Controllers.QuestionsController | 59 | 19 | 78 | 175 | 75.6% | 7 | 10 | 70% |
| Content.API.Controllers.SeriesController | 0 | 37 | 37 | 191 | 0% | 0 | 4 | 0% |
| Content.API.Controllers.StudyMaterialsController | 56 | 0 | 56 | 119 | 100% | 10 | 10 | 100% |
| Content.API.Controllers.WorkflowsController | 0 | 27 | 27 | 136 | 0% | 0 | 4 | 0% |
| Content.API.Middlewares.ExceptionHandlingMiddleware | 25 | 45 | 70 | 81 | 35.7% | 50 | 138 | 36.2% |
| Content.API.Middlewares.JwtMiddleware | 0 | 7 | 7 | 20 | 0% | 0 | 0 |  |
| **Content.Application** | **2748** | **864** | **3612** | **20521** | **76%** | **998** | **1614** | **61.8%** |
| Content.Application.Behaviors.ValidationBehavior<T1, T2> | 8 | 0 | 8 | 17 | 100% | 4 | 4 | 100% |
| Content.Application.Features.Commands.Answers.AnswerCommandHandlers | 77 | 76 | 153 | 225 | 50.3% | 46 | 94 | 48.9% |
| Content.Application.Features.Commands.Answers.CreateExpertAnswerCommand | 4 | 0 | 4 | 29 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Answers.CreateQuestionCommand | 0 | 3 | 3 | 29 | 0% | 0 | 0 |  |
| Content.Application.Features.Commands.Answers.DeleteExpertAnswerCommand | 4 | 0 | 4 | 29 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Answers.UpdateExpertAnswerCommand | 5 | 0 | 5 | 29 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Articles.ArticleHandlers | 67 | 0 | 67 | 101 | 100% | 44 | 46 | 95.6% |
| Content.Application.Features.Commands.Articles.CreateAlumniArticleCommand | 1 | 0 | 1 | 14 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Articles.CreateArticleCommand | 1 | 0 | 1 | 8 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Articles.DeleteAlumniArticleCommand | 0 | 1 | 1 | 14 | 0% | 0 | 0 |  |
| Content.Application.Features.Commands.Articles.DeleteArticleCommand | 1 | 0 | 1 | 8 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Articles.UpdateAlumniArticleCommand | 0 | 1 | 1 | 14 | 0% | 0 | 0 |  |
| Content.Application.Features.Commands.Articles.UpdateArticleCommand | 1 | 0 | 1 | 8 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.CourseReviews.CourseReviewCommandHandlers | 109 | 3 | 112 | 156 | 97.3% | 39 | 42 | 92.8% |
| Content.Application.Features.Commands.CourseReviews.CreateCourseReviewCommand | 3 | 0 | 3 | 19 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.CourseReviews.DeleteCourseReviewCommand | 4 | 0 | 4 | 19 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.CourseReviews.UpdateCourseReviewCommand | 5 | 0 | 5 | 19 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.CreateContentCommand | 0 | 1 | 1 | 3 | 0% | 0 | 0 |  |
| Content.Application.Features.Commands.News.CreateNewsCommand | 1 | 0 | 1 | 8 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.News.DeleteNewsCommand | 1 | 0 | 1 | 8 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.News.UpdateNewsCommand | 1 | 0 | 1 | 8 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Questions.AnswerCommandHandlers | 113 | 23 | 136 | 202 | 83% | 45 | 70 | 64.2% |
| Content.Application.Features.Commands.Questions.CommentCommandHandlers | 77 | 27 | 104 | 154 | 74% | 31 | 58 | 53.4% |
| Content.Application.Features.Commands.Questions.CreateAnswerCommand | 4 | 0 | 4 | 65 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Questions.CreateCommentCommand | 5 | 0 | 5 | 65 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Questions.CreateQuestionCommand | 3 | 0 | 3 | 65 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Questions.DeleteAnswerCommand | 5 | 0 | 5 | 65 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Questions.DeleteCommentCommand | 4 | 0 | 4 | 65 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Questions.DeleteQuestionCommand | 4 | 0 | 4 | 65 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Questions.MarkBestAnswerCommand | 5 | 0 | 5 | 65 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Questions.QuestionCommandHandlers | 121 | 17 | 138 | 184 | 87.6% | 40 | 56 | 71.4% |
| Content.Application.Features.Commands.Questions.UnmarkBestAnswerCommand | 4 | 0 | 4 | 65 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Questions.UpdateAnswerCommand | 6 | 0 | 6 | 65 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Questions.UpdateCommentCommand | 5 | 0 | 5 | 65 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Questions.UpdateQuestionCommand | 5 | 0 | 5 | 65 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Series.AddSeriesItemCommand | 4 | 0 | 4 | 38 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Series.CreateSeriesCommand | 3 | 0 | 3 | 38 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Series.DeleteSeriesCommand | 3 | 0 | 3 | 38 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Series.RemoveSeriesItemCommand | 4 | 0 | 4 | 38 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Series.ReorderSeriesItemsCommand | 4 | 0 | 4 | 38 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Series.SeriesCommandHandlers | 128 | 2 | 130 | 217 | 98.4% | 42 | 58 | 72.4% |
| Content.Application.Features.Commands.Series.UpdateSeriesCommand | 4 | 0 | 4 | 38 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.StudyMaterials.AddStudyMaterialLinkCommand | 3 | 0 | 3 | 26 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.StudyMaterials.DeleteStudyMaterialCommand | 3 | 0 | 3 | 26 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.StudyMaterials.StudyMaterialCommandHandlers | 122 | 1 | 123 | 171 | 99.1% | 33 | 42 | 78.5% |
| Content.Application.Features.Commands.StudyMaterials.UpdateStudyMaterialMetadataCommand | 4 | 0 | 4 | 26 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.StudyMaterials.UploadStudyMaterialFileCommand | 7 | 0 | 7 | 26 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Workflows.CreateWorkflowCommand | 3 | 0 | 3 | 26 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Workflows.DeleteWorkflowCommand | 3 | 0 | 3 | 26 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Workflows.UpdateWorkflowCommand | 4 | 0 | 4 | 26 | 100% | 0 | 0 |  |
| Content.Application.Features.Commands.Workflows.WorkflowCommandHandlers | 148 | 10 | 158 | 251 | 93.6% | 68 | 88 | 77.2% |
| Content.Application.Features.Handlers.Articles.AlumniArticleHandlers | 69 | 70 | 139 | 203 | 49.6% | 29 | 88 | 32.9% |
| Content.Application.Features.Handlers.News.NewsHandlers | 72 | 1 | 73 | 117 | 98.6% | 45 | 50 | 90% |
| Content.Application.Features.Queries.Answers.AnswerQueryHandlers | 0 | 27 | 27 | 55 | 0% | 0 | 34 | 0% |
| Content.Application.Features.Queries.Answers.GetAnswerDetailQuery | 0 | 4 | 4 | 20 | 0% | 0 | 0 |  |
| Content.Application.Features.Queries.Answers.GetQuestionAnswersQuery | 0 | 5 | 5 | 20 | 0% | 0 | 0 |  |
| Content.Application.Features.Queries.Answers.GetQuestionDetailQuery | 0 | 3 | 3 | 20 | 0% | 0 | 0 |  |
| Content.Application.Features.Queries.Articles.GetAlumniArticleQuery | 0 | 1 | 1 | 18 | 0% | 0 | 0 |  |
| Content.Application.Features.Queries.Articles.GetAlumniArticlesQuery | 0 | 10 | 10 | 18 | 0% | 0 | 0 |  |
| Content.Application.Features.Queries.Articles.GetArticleQuery | 1 | 0 | 1 | 9 | 100% | 0 | 0 |  |
| Content.Application.Features.Queries.Articles.GetArticlesQuery | 3 | 0 | 3 | 9 | 100% | 0 | 0 |  |
| Content.Application.Features.Queries.CourseReviews.CourseReviewQueryHandlers | 37 | 0 | 37 | 59 | 100% | 11 | 12 | 91.6% |
| Content.Application.Features.Queries.CourseReviews.GetCourseReviewDetailQuery | 4 | 0 | 4 | 23 | 100% | 0 | 0 |  |
| Content.Application.Features.Queries.CourseReviews.GetCourseReviewsListQuery | 13 | 0 | 13 | 23 | 100% | 0 | 0 |  |
| Content.Application.Features.Queries.GetContentQuery | 0 | 1 | 1 | 3 | 0% | 0 | 0 |  |
| Content.Application.Features.Queries.News.GetNewsItemQuery | 1 | 0 | 1 | 9 | 100% | 0 | 0 |  |
| Content.Application.Features.Queries.News.GetNewsListQuery | 3 | 0 | 3 | 9 | 100% | 0 | 0 |  |
| Content.Application.Features.Queries.Questions.GetAnswersByQuestionQuery | 0 | 4 | 4 | 36 | 0% | 0 | 0 |  |
| Content.Application.Features.Queries.Questions.GetCommentsByAnswerQuery | 2 | 2 | 4 | 36 | 50% | 0 | 0 |  |
| Content.Application.Features.Queries.Questions.GetCommentsByQuestionQuery | 0 | 4 | 4 | 36 | 0% | 0 | 0 |  |
| Content.Application.Features.Queries.Questions.GetQuestionDetailQuery | 4 | 0 | 4 | 36 | 100% | 0 | 0 |  |
| Content.Application.Features.Queries.Questions.GetQuestionsListQuery | 8 | 3 | 11 | 36 | 72.7% | 0 | 0 |  |
| Content.Application.Features.Queries.Questions.QuestionQueryHandlers | 9 | 28 | 37 | 72 | 24.3% | 5 | 24 | 20.8% |
| Content.Application.Features.Queries.Series.GetSeriesDetailQuery | 3 | 0 | 3 | 18 | 100% | 0 | 0 |  |
| Content.Application.Features.Queries.Series.GetSeriesListQuery | 0 | 7 | 7 | 18 | 0% | 0 | 0 |  |
| Content.Application.Features.Queries.Series.SeriesQueryHandlers | 28 | 1 | 29 | 51 | 96.5% | 8 | 10 | 80% |
| Content.Application.Features.Queries.StudyMaterials.DownloadStudyMaterialQuery | 3 | 0 | 3 | 24 | 100% | 0 | 0 |  |
| Content.Application.Features.Queries.StudyMaterials.GetStudyMaterialDetailQuery | 3 | 0 | 3 | 24 | 100% | 0 | 0 |  |
| Content.Application.Features.Queries.StudyMaterials.GetStudyMaterialsListQuery | 9 | 1 | 10 | 24 | 90% | 0 | 0 |  |
| Content.Application.Features.Queries.StudyMaterials.StudyMaterialQueryHandlers | 44 | 4 | 48 | 76 | 91.6% | 17 | 26 | 65.3% |
| Content.Application.Features.Queries.Workflows.GetWorkflowDetailQuery | 3 | 0 | 3 | 23 | 100% | 0 | 0 |  |
| Content.Application.Features.Queries.Workflows.GetWorkflowsListQuery | 2 | 6 | 8 | 23 | 25% | 0 | 0 |  |
| Content.Application.Features.Queries.Workflows.WorkflowQueryHandlers | 11 | 0 | 11 | 33 | 100% | 8 | 8 | 100% |
| Content.Application.Interfaces.StorageUploadResult | 5 | 1 | 6 | 28 | 83.3% | 0 | 0 |  |
| Content.Application.Validators.Answers.AnswerTextRules | 91 | 34 | 125 | 197 | 72.8% | 39 | 80 | 48.7% |
| Content.Application.Validators.Answers.CreateExpertAnswerValidator | 21 | 0 | 21 | 125 | 100% | 2 | 2 | 100% |
| Content.Application.Validators.Answers.CreateQuestionValidator | 0 | 25 | 25 | 125 | 0% | 0 | 10 | 0% |
| Content.Application.Validators.Answers.DeleteExpertAnswerValidator | 0 | 6 | 6 | 125 | 0% | 0 | 0 |  |
| Content.Application.Validators.Answers.GetAnswerDetailValidator | 0 | 6 | 6 | 125 | 0% | 0 | 0 |  |
| Content.Application.Validators.Answers.GetQuestionAnswersValidator | 0 | 7 | 7 | 125 | 0% | 0 | 0 |  |
| Content.Application.Validators.Answers.GetQuestionDetailValidator | 0 | 5 | 5 | 125 | 0% | 0 | 0 |  |
| Content.Application.Validators.Answers.UpdateExpertAnswerValidator | 0 | 16 | 16 | 125 | 0% | 0 | 2 | 0% |
| Content.Application.Validators.Articles.AlumniArticleTextRules | 154 | 38 | 192 | 300 | 80.2% | 98 | 142 | 69% |
| Content.Application.Validators.Articles.ArticleRequestValidator | 14 | 0 | 14 | 77 | 100% | 29 | 30 | 96.6% |
| Content.Application.Validators.Articles.CreateAlumniArticleValidator | 44 | 6 | 50 | 161 | 88% | 9 | 16 | 56.2% |
| Content.Application.Validators.Articles.CreateArticleValidator | 5 | 0 | 5 | 77 | 100% | 0 | 0 |  |
| Content.Application.Validators.Articles.DeleteAlumniArticleValidator | 0 | 6 | 6 | 161 | 0% | 0 | 0 |  |
| Content.Application.Validators.Articles.DeleteArticleValidator | 6 | 0 | 6 | 77 | 100% | 0 | 0 |  |
| Content.Application.Validators.Articles.GetAlumniArticlesValidator | 0 | 20 | 20 | 161 | 0% | 0 | 18 | 0% |
| Content.Application.Validators.Articles.GetAlumniArticleValidator | 0 | 5 | 5 | 161 | 0% | 0 | 0 |  |
| Content.Application.Validators.Articles.GetArticlesValidator | 13 | 0 | 13 | 77 | 100% | 13 | 14 | 92.8% |
| Content.Application.Validators.Articles.GetArticleValidator | 5 | 0 | 5 | 77 | 100% | 0 | 0 |  |
| Content.Application.Validators.Articles.UpdateAlumniArticleValidator | 0 | 52 | 52 | 161 | 0% | 0 | 16 | 0% |
| Content.Application.Validators.Articles.UpdateArticleValidator | 7 | 0 | 7 | 77 | 100% | 0 | 0 |  |
| Content.Application.Validators.CourseReviews.CourseReviewTextRules | 23 | 0 | 23 | 42 | 100% | 8 | 18 | 44.4% |
| Content.Application.Validators.CourseReviews.CreateCourseReviewCommandValidator | 8 | 0 | 8 | 247 | 100% | 0 | 0 |  |
| Content.Application.Validators.CourseReviews.CreateCourseReviewRequestValidator | 53 | 0 | 53 | 247 | 100% | 0 | 0 |  |
| Content.Application.Validators.CourseReviews.DeleteCourseReviewCommandValidator | 7 | 0 | 7 | 247 | 100% | 0 | 0 |  |
| Content.Application.Validators.CourseReviews.GetCourseReviewDetailQueryValidator | 5 | 0 | 5 | 247 | 100% | 0 | 0 |  |
| Content.Application.Validators.CourseReviews.GetCourseReviewsListQueryValidator | 59 | 0 | 59 | 247 | 100% | 0 | 0 |  |
| Content.Application.Validators.CourseReviews.UpdateCourseReviewCommandValidator | 10 | 0 | 10 | 247 | 100% | 0 | 0 |  |
| Content.Application.Validators.CourseReviews.UpdateCourseReviewRequestValidator | 43 | 0 | 43 | 247 | 100% | 0 | 0 |  |
| Content.Application.Validators.Questions.CreateAnswerCommandValidator | 0 | 10 | 10 | 351 | 0% | 0 | 0 |  |
| Content.Application.Validators.Questions.CreateAnswerRequestValidator | 8 | 0 | 8 | 351 | 100% | 0 | 0 |  |
| Content.Application.Validators.Questions.CreateCommentCommandValidator | 11 | 0 | 11 | 351 | 100% | 2 | 2 | 100% |
| Content.Application.Validators.Questions.CreateCommentRequestValidator | 12 | 0 | 12 | 351 | 100% | 0 | 0 |  |
| Content.Application.Validators.Questions.CreateQuestionCommandValidator | 8 | 0 | 8 | 351 | 100% | 0 | 0 |  |
| Content.Application.Validators.Questions.CreateQuestionRequestValidator | 25 | 0 | 25 | 351 | 100% | 0 | 0 |  |
| Content.Application.Validators.Questions.DeleteAnswerCommandValidator | 0 | 9 | 9 | 351 | 0% | 0 | 0 |  |
| Content.Application.Validators.Questions.DeleteCommentCommandValidator | 0 | 7 | 7 | 351 | 0% | 0 | 0 |  |
| Content.Application.Validators.Questions.DeleteQuestionCommandValidator | 0 | 7 | 7 | 351 | 0% | 0 | 0 |  |
| Content.Application.Validators.Questions.GetQuestionDetailQueryValidator | 0 | 5 | 5 | 351 | 0% | 0 | 0 |  |
| Content.Application.Validators.Questions.GetQuestionsListQueryValidator | 33 | 0 | 33 | 351 | 100% | 0 | 0 |  |
| Content.Application.Validators.Questions.MarkBestAnswerCommandValidator | 0 | 9 | 9 | 351 | 0% | 0 | 0 |  |
| Content.Application.Validators.Questions.QuestionTextRules | 5 | 0 | 5 | 351 | 100% | 4 | 4 | 100% |
| Content.Application.Validators.Questions.UnmarkBestAnswerCommandValidator | 0 | 7 | 7 | 351 | 0% | 0 | 0 |  |
| Content.Application.Validators.Questions.UpdateAnswerCommandValidator | 0 | 12 | 12 | 351 | 0% | 0 | 0 |  |
| Content.Application.Validators.Questions.UpdateAnswerRequestValidator | 0 | 8 | 8 | 351 | 0% | 0 | 0 |  |
| Content.Application.Validators.Questions.UpdateCommentCommandValidator | 0 | 10 | 10 | 351 | 0% | 0 | 0 |  |
| Content.Application.Validators.Questions.UpdateCommentRequestValidator | 0 | 7 | 7 | 351 | 0% | 0 | 0 |  |
| Content.Application.Validators.Questions.UpdateQuestionCommandValidator | 0 | 10 | 10 | 351 | 0% | 0 | 0 |  |
| Content.Application.Validators.Questions.UpdateQuestionRequestValidator | 0 | 29 | 29 | 351 | 0% | 0 | 0 |  |
| Content.Application.Validators.Series.SeriesTextRules | 34 | 0 | 34 | 59 | 100% | 8 | 8 | 100% |
| Content.Application.Validators.StudyMaterials.AddMaterialLinkRequestValidator | 53 | 0 | 53 | 329 | 100% | 0 | 0 |  |
| Content.Application.Validators.StudyMaterials.AddStudyMaterialLinkCommandValidator | 0 | 8 | 8 | 329 | 0% | 0 | 0 |  |
| Content.Application.Validators.StudyMaterials.DeleteStudyMaterialCommandValidator | 7 | 0 | 7 | 329 | 100% | 0 | 0 |  |
| Content.Application.Validators.StudyMaterials.DownloadStudyMaterialQueryValidator | 7 | 0 | 7 | 329 | 100% | 0 | 0 |  |
| Content.Application.Validators.StudyMaterials.GetStudyMaterialDetailQueryValidator | 7 | 0 | 7 | 329 | 100% | 0 | 0 |  |
| Content.Application.Validators.StudyMaterials.GetStudyMaterialsListQueryValidator | 45 | 0 | 45 | 329 | 100% | 1 | 2 | 50% |
| Content.Application.Validators.StudyMaterials.StudyMaterialTextRules | 92 | 12 | 104 | 153 | 88.4% | 120 | 212 | 56.6% |
| Content.Application.Validators.StudyMaterials.UpdateMaterialMetadataRequestValidator | 53 | 0 | 53 | 329 | 100% | 0 | 0 |  |
| Content.Application.Validators.StudyMaterials.UpdateStudyMaterialMetadataCommandValidator | 10 | 0 | 10 | 329 | 100% | 0 | 0 |  |
| Content.Application.Validators.StudyMaterials.UploadMaterialFileRequestValidator | 45 | 0 | 45 | 329 | 100% | 0 | 0 |  |
| Content.Application.Validators.StudyMaterials.UploadStudyMaterialFileCommandValidator | 19 | 0 | 19 | 329 | 100% | 0 | 0 |  |
| Content.Application.Validators.Workflows.CreateWorkflowValidator | 51 | 5 | 56 | 177 | 91% | 10 | 18 | 55.5% |
| Content.Application.Validators.Workflows.DeleteWorkflowValidator | 0 | 5 | 5 | 177 | 0% | 0 | 0 |  |
| Content.Application.Validators.Workflows.GetWorkflowDetailValidator | 0 | 5 | 5 | 177 | 0% | 0 | 0 |  |
| Content.Application.Validators.Workflows.GetWorkflowsListValidator | 0 | 20 | 20 | 177 | 0% | 0 | 8 | 0% |
| Content.Application.Validators.Workflows.UpdateWorkflowValidator | 0 | 59 | 59 | 177 | 0% | 0 | 16 | 0% |
| Content.Application.Validators.Workflows.WorkflowTextRules | 217 | 46 | 263 | 426 | 82.5% | 140 | 186 | 75.2% |
| **Content.Domain** | **161** | **29** | **190** | **325** | **84.7%** | **0** | **0** | **** |
| Content.Domain.Entities.Answer | 14 | 0 | 14 | 20 | 100% | 0 | 0 |  |
| Content.Domain.Entities.Article | 18 | 0 | 18 | 25 | 100% | 0 | 0 |  |
| Content.Domain.Entities.Comment | 13 | 6 | 19 | 25 | 68.4% | 0 | 0 |  |
| Content.Domain.Entities.ContentTag | 4 | 10 | 14 | 20 | 28.5% | 0 | 0 |  |
| Content.Domain.Entities.CourseReview | 18 | 2 | 20 | 31 | 90% | 0 | 0 |  |
| Content.Domain.Entities.Question | 19 | 2 | 21 | 32 | 90.4% | 0 | 0 |  |
| Content.Domain.Entities.Series | 11 | 0 | 11 | 17 | 100% | 0 | 0 |  |
| Content.Domain.Entities.SeriesItem | 7 | 2 | 9 | 15 | 77.7% | 0 | 0 |  |
| Content.Domain.Entities.StudyMaterial | 18 | 2 | 20 | 31 | 90% | 0 | 0 |  |
| Content.Domain.Entities.Workflow | 16 | 2 | 18 | 29 | 88.8% | 0 | 0 |  |
| Content.Domain.Entities.WorkflowStep | 9 | 0 | 9 | 15 | 100% | 0 | 0 |  |
| Content.Domain.Events.ContentCreatedEvent | 0 | 1 | 1 | 3 | 0% | 0 | 0 |  |
| Content.Domain.Exceptions.AnswerException | 2 | 0 | 2 | 10 | 100% | 0 | 0 |  |
| Content.Domain.Exceptions.ArticleException | 2 | 0 | 2 | 6 | 100% | 0 | 0 |  |
| Content.Domain.Exceptions.ContentException | 0 | 1 | 1 | 8 | 0% | 0 | 0 |  |
| Content.Domain.Exceptions.CourseReviewException | 2 | 0 | 2 | 6 | 100% | 0 | 0 |  |
| Content.Domain.Exceptions.QuestionException | 2 | 0 | 2 | 6 | 100% | 0 | 0 |  |
| Content.Domain.Exceptions.SeriesException | 2 | 0 | 2 | 10 | 100% | 0 | 0 |  |
| Content.Domain.Exceptions.StudyMaterialException | 2 | 0 | 2 | 7 | 100% | 0 | 0 |  |
| Content.Domain.Exceptions.WorkflowException | 2 | 0 | 2 | 6 | 100% | 0 | 0 |  |
| Content.Domain.ValueObjects.ContentValueObject | 0 | 1 | 1 | 3 | 0% | 0 | 0 |  |
| **Content.Infrastructure** | **168** | **1197** | **1365** | **1854** | **12.3%** | **92** | **468** | **19.6%** |
| Content.Infrastructure.Messaging.IntegrationEventHandler | 0 | 58 | 58 | 68 | 0% | 0 | 68 | 0% |
| Content.Infrastructure.Persistence.Context.ContentDbContext | 0 | 268 | 268 | 290 | 0% | 0 | 0 |  |
| Content.Infrastructure.Persistence.Repositories.AnswerRepository | 0 | 58 | 58 | 89 | 0% | 0 | 2 | 0% |
| Content.Infrastructure.Persistence.Repositories.ArticleRepository | 0 | 51 | 51 | 75 | 0% | 0 | 28 | 0% |
| Content.Infrastructure.Persistence.Repositories.CourseReviewRepository | 0 | 117 | 117 | 157 | 0% | 0 | 44 | 0% |
| Content.Infrastructure.Persistence.Repositories.QuestionRepository | 0 | 221 | 221 | 280 | 0% | 0 | 62 | 0% |
| Content.Infrastructure.Persistence.Repositories.SeriesRepository | 0 | 90 | 90 | 148 | 0% | 0 | 20 | 0% |
| Content.Infrastructure.Persistence.Repositories.StudyMaterialRepository | 0 | 94 | 94 | 124 | 0% | 0 | 30 | 0% |
| Content.Infrastructure.Persistence.Repositories.WorkflowRepository | 0 | 89 | 89 | 142 | 0% | 0 | 34 | 0% |
| Content.Infrastructure.Security.RichTextSanitizer | 22 | 0 | 22 | 34 | 100% | 12 | 12 | 100% |
| Content.Infrastructure.Storage.CloudflareR2StorageService | 0 | 134 | 134 | 205 | 0% | 0 | 34 | 0% |
| Content.Infrastructure.Storage.LocalFileStorageService | 71 | 8 | 79 | 129 | 89.8% | 26 | 32 | 81.2% |
| Content.Infrastructure.Storage.StoragePathResolver | 75 | 9 | 84 | 113 | 89.2% | 54 | 102 | 52.9% |
| **FHub.Messaging** | **4** | **300** | **304** | **746** | **1.3%** | **1** | **186** | **0.5%** |
| FHub.Messaging.EventStore | 0 | 89 | 89 | 109 | 0% | 0 | 48 | 0% |
| FHub.Messaging.IntegrationDbContext | 0 | 42 | 42 | 58 | 0% | 0 | 34 | 0% |
| FHub.Messaging.IntegrationEvent | 0 | 17 | 17 | 58 | 0% | 0 | 18 | 0% |
| FHub.Messaging.IntegrationRegistration | 4 | 4 | 8 | 138 | 50% | 1 | 2 | 50% |
| FHub.Messaging.KafkaService<T> | 0 | 96 | 96 | 138 | 0% | 0 | 48 | 0% |
| FHub.Messaging.KafkaSettings | 0 | 1 | 1 | 138 | 0% | 0 | 0 |  |
| FHub.Messaging.ProjectionStore | 0 | 35 | 35 | 49 | 0% | 0 | 22 | 0% |
| FHub.Messaging.Sql | 0 | 16 | 16 | 58 | 0% | 0 | 14 | 0% |

