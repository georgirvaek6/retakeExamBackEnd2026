using RestSharp;
using RestSharp.Authenticators;
using RetakeExam.DTO;
using System.Net;
using System.Text.Json;

namespace RetakeExam
{
    public class Tests
    {
        private const string BaseUrl = "http://144.91.123.158:91";
        private const string Email = "kate@kate.bg";
        private const string Password = "kate123";

        private static string? lastCreatedRevueId;

        private static RestClient client = null;


        [OneTimeSetUp]

        public async Task Authenticate()
        {
            var loginClient = new RestClient(BaseUrl);
            var loginRequest = new RestRequest("/api/User/Authentication", Method.Post);

            loginRequest.AddJsonBody(new

            { email = "kate@kate.bg",

                password = "kate123"

            });

            RestResponse loginResponse = await loginClient.ExecuteAsync(loginRequest);

            Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Authentication failed");
            Assert.That(loginResponse.Content, Is.Not.Null.And.Not.Empty, "Authentication response data is null or empty");

            using JsonDocument document = JsonDocument.Parse(loginResponse.Content);

            string token = document.RootElement.GetProperty("accessToken").GetString();

            Assert.That(token, Is.Not.Null.And.Not.Empty, "Access token is null or empty");


            client = new RestClient(new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(token)
            });
        }

        [OneTimeTearDown]
        public void DisposeClient()
        {
            client?.Dispose();
        }


        [Test, Order(1)]
        public async Task CreateNewReviewWithRequiredFields_ShouldCreateReview()

        {
            var request = new RestRequest("/api/Revue/Create", Method.Post);
            request.AddJsonBody(new
            {
                title = "Test Review",
                url = "",
                description = "This is a test review."
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Content, Does.Contain("Successfully created!"));

        }
        [Test, Order(2)]
        public async Task GetAllRevues_ShouldReturnAllRevues()

        {
            var request = new RestRequest("/api/Revue/All", Method.Get);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

            using JsonDocument document = JsonDocument.Parse(response.Content);
            JsonElement revues = document.RootElement;

            Assert.That(revues.ValueKind, Is.EqualTo(JsonValueKind.Array), "Response is not an array");
            Assert.That(revues.GetArrayLength(), Is.GreaterThan(0), "Revues array should not be empty.");

            lastCreatedRevueId = revues[revues.GetArrayLength() - 1].GetProperty("id").GetString();



        }
        [Test, Order(3)]
        public async Task EditLastRevue_ShouldEditReview()
        {
            Assert.That(lastCreatedRevueId, Is.Not.Null.And.Not.Empty, "lastCreatedRevueId is null or empty.");

            var request = new RestRequest("/api/Revue/Edit", Method.Put);
            request.AddQueryParameter("revueId", lastCreatedRevueId);
            request.AddJsonBody(new RevueDTO
            {
                Title = "Edited test revue",
                Description = "Revue edited by an automated test.",
                Url = ""
            });

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
            Assert.That(response.Data!.Msg, Is.EqualTo("Edited successfully"));

        }
        [Test, Order(4)]
        public async Task DeleteEditedRevue_ShouldDeleteReview()
        {
            Assert.That(lastCreatedRevueId, Is.Not.Null.And.Not.Empty, "lastCreatedRevueId is null or empty.");

            var request = new RestRequest("/api/Revue/Delete", Method.Delete);
            request.AddQueryParameter("revueId", lastCreatedRevueId);

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
            Assert.That(response.Data!.Msg, Is.EqualTo("The revue is deleted!"));
        }

        [Test, Order(5)]
        public async Task CreateReviewWithoutRequiredFields_ShouldReturnBadRequest()
        {
            var request = new RestRequest("/api/Revue/Create", Method.Post);
            request.AddJsonBody(new
            {
                url = ""
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), response.Content);
        }

        [Test, Order(6)]
        public async Task EditNonExistingRevue_ShouldReturnBadRequest()
        {
            var nonExistingId = Guid.NewGuid().ToString();

            var request = new RestRequest("/api/Revue/Edit", Method.Put);
            request.AddQueryParameter("revueId", nonExistingId);
            request.AddJsonBody(new RevueDTO
            {
                Title = "Edited non-existing revue",
                Description = "Attempting to edit a revue that does not exist.",
                Url = ""
            });

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), response.Content);
            Assert.That(response.Data!.Msg, Is.EqualTo("There is no such revue!"));
        }

        [Test, Order(7)]
        public async Task DeleteNonExistingRevue_ShouldReturnBadRequest()
        {
            var nonExistingId = Guid.NewGuid().ToString();

            var request = new RestRequest("/api/Revue/Delete", Method.Delete);
            request.AddQueryParameter("revueId", nonExistingId);

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), response.Content);
            Assert.That(response.Data!.Msg, Is.EqualTo("There is no such revue!"));
        }


    }

}

