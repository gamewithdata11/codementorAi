// Store the latest submitted code ID
let latestSubmissionId = null;
let scoreChartInstance = null;
let topicChartInstance = null;

// Update Chart.js colours when the dashboard theme changes
function applyChartTheme() {
    const isDark = document.body.classList.contains("dark-mode");

    const textColor = isDark ? "#cbd5e1" : "#475569";
    const gridColor = isDark
        ? "rgba(148, 163, 184, 0.15)"
        : "rgba(148, 163, 184, 0.20)";

    [scoreChartInstance, topicChartInstance].forEach(chart => {
        if (!chart) return;

        if (chart.options.plugins.legend) {
            chart.options.plugins.legend.labels.color = textColor;
        }

        ["x", "y"].forEach(axis => {
            if (chart.options.scales[axis]) {
                chart.options.scales[axis].ticks.color = textColor;
                chart.options.scales[axis].grid.color = gridColor;
                chart.options.scales[axis].border.color = gridColor;
            }
        });

        chart.update();
    });
}

async function loadDashboard() {
    const status = document.getElementById("status");

    try {
        status.textContent = "Connecting to CodeMentorAI...";

        // Get JWT token from login session
        const token = sessionStorage.getItem("accessToken");

        if (!token) {
            window.location.replace("/login.html");
            return;
        }

        // 1. Load Dashboard API
        const response = await fetch("/api/Dashboard", {
            method: "GET",
            headers: {
                "Authorization": `Bearer ${token}`,
                "Content-Type": "application/json"
            }
        });

        if (response.status === 401) {
            sessionStorage.removeItem("accessToken");
            sessionStorage.removeItem("studentName");
            sessionStorage.removeItem("studentEmail");

            window.location.replace("/login.html");
            return;
        }

        if (!response.ok) {
            throw new Error(`Dashboard API error: ${response.status}`);
        }

        const data = await response.json();


        // Display student profile
        document.getElementById("profileStudentId").textContent =
            data.student.studentId;

        document.getElementById("profileFullName").textContent =
            data.student.fullName;

        document.getElementById("profileEmail").textContent =
            data.student.email;

        // Display account creation date
        if (data.student.createdAt) {

            const timestamp = data.student.createdAt;

            const utcTimestamp =
                /(?:Z|[+-]\d{2}:\d{2})$/i.test(timestamp)
                    ? timestamp
                    : timestamp + "Z";

            const createdDate = new Date(utcTimestamp);

            document.getElementById("profileCreatedAt").textContent =
                createdDate.toLocaleDateString("en-IN", {
                    day: "2-digit",
                    month: "long",
                    year: "numeric"
                });

        } else {
            document.getElementById("profileCreatedAt").textContent =
                "Not available";
        }


        // Display detailed student profile
        document.getElementById("profileStudentId").textContent =
            data.student.studentId;

        document.getElementById("profileFullName").textContent =
            data.student.fullName;

        document.getElementById("profileEmail").textContent =
            data.student.email;

        // Display account creation date
        if (data.student.createdAt) {
            const timestamp = data.student.createdAt;

            const utcTimestamp =
                /(?:Z|[+-]\d{2}:\d{2})$/i.test(timestamp)
                    ? timestamp
                    : timestamp + "Z";

            const createdDate = new Date(utcTimestamp);

            document.getElementById("profileCreatedAt").textContent =
                createdDate.toLocaleDateString("en-IN", {
                    day: "2-digit",
                    month: "long",
                    year: "numeric"
                });
        } else {
            document.getElementById("profileCreatedAt").textContent =
                "Not available";
        }


        // Display dashboard statistics
        document.getElementById("submissions").textContent =
            data.statistics.totalSubmissions;

        document.getElementById("reviews").textContent =
            data.statistics.totalReviews;

        document.getElementById("averageScore").textContent =
            Number(data.statistics.averageScore).toFixed(2) + "/100";

        document.getElementById("skills").textContent =
            data.statistics.skillsLearned;


        // Display recent submissions with View Code buttons
        const recentContainer =
            document.getElementById("recentSubmissions");

        recentContainer.replaceChildren();

        if (data.recentSubmissions.length === 0) {
            recentContainer.textContent = "No submissions found.";
        } else {
            data.recentSubmissions.forEach(item => {
                const card = document.createElement("div");
                card.className = "submission-item";

                const details = document.createElement("p");

                details.textContent =
                    `Submission #${item.submissionId} | ` +
                    `${item.topic || "General"} | ${item.language}`;

                const date = document.createElement("p");
                date.textContent =
                    `Submitted: ${new Date(item.submittedAt).toLocaleString()}`;

                const viewButton = document.createElement("button");
                viewButton.textContent = "View Code";

                viewButton.addEventListener("click", async () => {
                    try {
                        const submissionsResponse = await fetch(
                            "/api/Submissions",
                            {
                                headers: {
                                    "Authorization": `Bearer ${token}`
                                }
                            }
                        );

                        if (!submissionsResponse.ok) {
                            throw new Error(
                                `API error: ${submissionsResponse.status}`
                            );
                        }

                        const submissions =
                            await submissionsResponse.json();

                        const selectedSubmission =
                            submissions.find(s =>
                                s.submissionId === item.submissionId
                            );

                        if (!selectedSubmission) {
                            alert("Submission not found.");
                            return;
                        }

                        const codeWindow = window.open("", "_blank");

                        if (!codeWindow) {
                            alert("Please allow pop-ups to view your code.");
                            return;
                        }

                        const heading =
                            codeWindow.document.createElement("h2");

                        heading.textContent =
                            `Submission #${selectedSubmission.submissionId}`;

                        const topic =
                            codeWindow.document.createElement("p");

                        topic.textContent =
                            `Topic: ${selectedSubmission.topic}`;

                        const codeBlock =
                            codeWindow.document.createElement("pre");

                        const code =
                            codeWindow.document.createElement("code");

                        code.textContent = selectedSubmission.code;

                        codeBlock.appendChild(code);

                        codeWindow.document.body.append(
                            heading,
                            topic,
                            codeBlock
                        );

                        codeWindow.document.title = "Submitted Code";

                    } catch (error) {
                        console.error("View code error:", error);
                        alert("Unable to retrieve submitted code.");
                    }
                });


                // Create Review Again button
                const reviewAgainButton = document.createElement("button");
                reviewAgainButton.textContent = "Review Again";

                // Area to display the new AI review
                const reviewOutput = document.createElement("div");
                reviewOutput.className = "review-output";

                reviewAgainButton.addEventListener("click", async () => {
                    try {
                        reviewAgainButton.disabled = true;
                        reviewAgainButton.textContent = "Reviewing...";

                        reviewOutput.textContent =
                            "Gemini AI is reviewing this submission...";

                        const reviewResponse = await fetch(
                            `/api/CodeReview/${item.submissionId}`,
                            {
                                method: "POST",
                                headers: {
                                    "Authorization": `Bearer ${token}`,
                                    "Content-Type": "application/json"
                                }
                            }
                        );

                        if (reviewResponse.status === 401) {
                            sessionStorage.removeItem("accessToken");
                            reviewOutput.textContent =
                                "Session expired. Please authenticate again.";
                            return;
                        }

                        if (!reviewResponse.ok) {
                            throw new Error(`Review failed: HTTP ${reviewResponse.status}`);
                        }

                        const result = await reviewResponse.json();

                        reviewOutput.replaceChildren();

                        const heading = document.createElement("h3");
                        heading.textContent = `AI Review: ${result.score}/100`;

                        const feedback = document.createElement("p");
                        feedback.textContent = `Feedback: ${result.feedback}`;

                        const strengths = document.createElement("p");
                        strengths.textContent = `Strengths: ${result.strengths}`;

                        const improvements = document.createElement("p");
                        improvements.textContent =
                            `Improvements: ${result.improvements}`;

                        reviewOutput.append(
                            heading,
                            feedback,
                            strengths,
                            improvements
                        );

                    } catch (error) {
                        console.error("Review Again Error:", error);
                        reviewOutput.textContent =
                            "Unable to review this submission. Please try again.";
                    } finally {
                        reviewAgainButton.disabled = false;
                        reviewAgainButton.textContent = "Review Again";
                    }
                });

                // Add all elements to the submission card
                card.append(
                    details,
                    date,
                    viewButton,
                    reviewAgainButton,
                    reviewOutput
                );

                recentContainer.appendChild(card);

            });
        }


        // 2. Load Analytics API
        const analyticsResponse = await fetch("/api/Analytics", {
            method: "GET",
            headers: {
                "Authorization": `Bearer ${token}`,
                "Content-Type": "application/json"
            }
        });

        if (!analyticsResponse.ok) {
            throw new Error(
                `Analytics API error: ${analyticsResponse.status}`
            );
        }

        const analytics = await analyticsResponse.json();


        // Personalized learning recommendation
        const recommendationMessage =
            document.getElementById("recommendationMessage");

        const recommendationDetails =
            document.getElementById("recommendationDetails");

        const topics = analytics.topicPerformance || [];

        recommendationDetails.replaceChildren();

        if (topics.length === 0) {
            recommendationMessage.textContent =
                "Start submitting code to receive personalized learning recommendations.";
        } else {
            // Find the topic with the lowest average score
            const weakestTopic = [...topics].sort(
                (a, b) => Number(a.averageScore) - Number(b.averageScore)
            )[0];

            const topicName = document.createElement("h3");
            topicName.textContent = weakestTopic.topic;

            const topicScore = document.createElement("p");
            topicScore.textContent =
                `Current average score: ${Number(weakestTopic.averageScore).toFixed(2)}/100`;

            const topicReviews = document.createElement("p");
            topicReviews.textContent =
                `Reviews completed: ${weakestTopic.totalReviews}`;

            recommendationMessage.textContent =
                "Your lowest-scoring topic needs extra practice. Focus on improving it next.";

            recommendationDetails.append(
                topicName,
                topicScore,
                topicReviews
            );
        }


        document.getElementById("chartHighestScore").textContent =
            analytics.overallPerformance.highestScore + "/100";

        document.getElementById("chartLowestScore").textContent =
            analytics.overallPerformance.lowestScore + "/100";

        document.getElementById("chartTotalReviews").textContent =
            analytics.overallPerformance.totalReviews;


        // Destroy previous charts before refreshing
        if (scoreChartInstance) {
            scoreChartInstance.destroy();
        }

        if (topicChartInstance) {
            topicChartInstance.destroy();
        }

        // Recent review scores
        const scoreCanvas = document.getElementById("scoreChart");

        if (scoreCanvas && typeof Chart !== "undefined") {
            scoreChartInstance = new Chart(scoreCanvas, {
                type: "line",
                data: {
                    labels: analytics.recentPerformance.map(
                        (item, index) => `Review ${analytics.recentPerformance.length - index}`
                    ),
                    datasets: [{
                        label: "AI Review Score",
                        data: analytics.recentPerformance.map(
                            item => item.score
                        ),
                        borderColor: "#4056b4",
                        backgroundColor: "rgba(64, 86, 180, 0.15)",
                        fill: true,
                        tension: 0.3
                    }]
                },

                options: {
                    responsive: true,
                    maintainAspectRatio: false,

                    plugins: {
                        legend: {
                            labels: {
                                color: "#475569",
                                font: {
                                    size: 13
                                }
                            }
                        }
                    },

                    scales: {
                        x: {
                            ticks: {
                                color: "#475569"
                            },
                            grid: {
                                color: "rgba(148, 163, 184, 0.20)"
                            }
                        },
                        y: {
                            beginAtZero: true,
                            max: 100,
                            ticks: {
                                color: "#475569"
                            },
                            grid: {
                                color: "rgba(148, 163, 184, 0.20)"
                            }
                        }
                    }
                }

            });
        }

        // Topic-wise average scores
        const topicCanvas = document.getElementById("topicChart");

        if (topicCanvas && typeof Chart !== "undefined") {
            topicChartInstance = new Chart(topicCanvas, {
                type: "bar",
                data: {
                    labels: analytics.topicPerformance.map(
                        item => item.topic
                    ),
                    datasets: [{
                        label: "Average Score",
                        data: analytics.topicPerformance.map(
                            item => item.averageScore
                        ),
                        backgroundColor: "#4056b4",
                        borderRadius: 6
                    }]
                },

                options: {
                    responsive: true,
                    maintainAspectRatio: false,

                    plugins: {
                        legend: {
                            labels: {
                                color: "#475569",
                                font: {
                                    size: 13
                                }
                            }
                        }
                    },

                    scales: {
                        x: {
                            ticks: {
                                color: "#475569"
                            },
                            grid: {
                                display: false
                            }
                        },
                        y: {
                            beginAtZero: true,
                            max: 100,
                            ticks: {
                                color: "#475569"
                            },
                            grid: {
                                color: "rgba(148, 163, 184, 0.20)"
                            }
                        }
                    }
                }

            });
            // Apply the currently selected dashboard theme
            applyChartTheme();
        }


        console.log("Analytics API response:", analytics);

        // Display highest and lowest scores
        document.getElementById("highestScore").textContent =
            analytics.overallPerformance.highestScore;

        document.getElementById("lowestScore").textContent =
            analytics.overallPerformance.lowestScore;

        // Display topic-wise performance

        // Display topic-wise performance
        const topicContainer =
            document.getElementById("topicPerformance");

        topicContainer.replaceChildren();

        if (analytics.topicPerformance.length === 0) {
            topicContainer.textContent = "No topic data available.";
        } else {
            analytics.topicPerformance.forEach(item => {

                const card = document.createElement("div");
                card.className = "analytics-topic-card";

                const heading = document.createElement("h4");
                heading.textContent = item.topic;

                const score = document.createElement("p");

                const numericScore = Math.max(
                    0,
                    Math.min(100, Number(item.averageScore) || 0)
                );

                score.textContent =
                    `Average Score: ${numericScore.toFixed(2)}/100`;

                const progressTrack = document.createElement("div");
                progressTrack.className = "analytics-progress-track";

                const progressBar = document.createElement("div");
                progressBar.className = "analytics-progress-bar";
                progressBar.style.width = `${numericScore}%`;

                progressTrack.appendChild(progressBar);

                const reviews = document.createElement("p");
                reviews.textContent =
                    `Total Reviews: ${item.totalReviews}`;

                card.append(
                    heading,
                    score,
                    progressTrack,
                    reviews
                );

                topicContainer.appendChild(card);
            });
        }


        // Display recent review scores

        // Display recent review scores
        const performanceContainer =
            document.getElementById("recentPerformance");

        performanceContainer.replaceChildren();

        if (analytics.recentPerformance.length === 0) {
            performanceContainer.textContent = "No reviews available.";
        } else {
            analytics.recentPerformance.forEach(item => {

                const card = document.createElement("div");
                card.className = "recent-review-card";

                const heading = document.createElement("h4");
                heading.textContent = item.topic || "General";

                const scoreValue = Math.max(
                    0,
                    Math.min(100, Number(item.score) || 0)
                );

                const score = document.createElement("span");
                score.className = "recent-review-score";
                score.textContent = `${scoreValue}/100`;

                const progressTrack = document.createElement("div");
                progressTrack.className = "recent-review-track";

                const progressBar = document.createElement("div");
                progressBar.className = "recent-review-bar";

                progressBar.style.width = `${scoreValue}%`;

                if (scoreValue >= 80) {
                    progressBar.style.background = "#16a34a";
                } else if (scoreValue >= 60) {
                    progressBar.style.background = "#f59e0b";
                } else {
                    progressBar.style.background = "#dc2626";
                }

                progressTrack.appendChild(progressBar);

                const cardHeader = document.createElement("div");
                cardHeader.className = "recent-review-header";

                cardHeader.append(heading, score);

                card.append(cardHeader, progressTrack);

                performanceContainer.appendChild(card);
            });
        }


        status.textContent =
            "Dashboard and analytics loaded successfully!";
        await loadPracticeHistory();

        // 3. Load Student Skills API
        const skillsResponse = await fetch("/api/StudentSkills", {
            method: "GET",
            headers: {
                "Authorization": `Bearer ${token}`,
                "Content-Type": "application/json"
            }
        });

        if (!skillsResponse.ok) {
            throw new Error(
                `Student Skills API error: ${skillsResponse.status}`
            );
        }

        const skills = await skillsResponse.json();

        console.log("Student Skills:", skills);

        // Display student learning progress
        const skillsContainer =
            document.getElementById("skillsProgress");

        skillsContainer.replaceChildren();

        if (skills.length === 0) {
            skillsContainer.textContent = "No skills tracked yet.";
        } else {
            skills.forEach(skill => {
                const card = document.createElement("div");
                card.className = "skill-item";

                const heading = document.createElement("h4");
                heading.textContent = skill.topic;

                const attempts = document.createElement("p");
                attempts.textContent =
                    `Total Attempts: ${skill.totalAttempts}`;

                const score = document.createElement("p");
                score.textContent =
                    `Average Score: ${skill.averageScore.toFixed(2)}/100`;

                const progressTrack = document.createElement("div");
                progressTrack.className = "progress-track";

                const progressBar = document.createElement("div");
                progressBar.className = "progress-bar";

                const safeScore = Math.max(
                    0,
                    Math.min(100, skill.averageScore)
                );

                progressBar.style.width = `${safeScore}%`;

                progressTrack.appendChild(progressBar);

                const lastPracticed = document.createElement("p");

                if (skill.lastPracticedAt) {
                    const timestamp = skill.lastPracticedAt;

                    // Treat timestamps without a timezone as UTC
                    const utcTimestamp =
                        /(?:Z|[+-]\d{2}:\d{2})$/i.test(timestamp)
                            ? timestamp
                            : timestamp + "Z";

                    const localDate = new Date(utcTimestamp);

                    lastPracticed.textContent =
                        `Last Practiced: ${localDate.toLocaleString()}`;
                } else {
                    lastPracticed.textContent = "Not practiced yet";
                }

                card.append(
                    heading,
                    attempts,
                    score,
                    progressTrack,
                    lastPracticed
                );

                skillsContainer.appendChild(card);
            });
        }

    } catch (error) {
        console.error("CodeMentorAI error:", error);

        status.textContent =
            "Unable to load dashboard or analytics. Check the browser console.";
    }
}

// STEP 77: Handle Code Submission Form

document.getElementById("codeSubmissionForm")
    .addEventListener("submit", async function (event) {

        event.preventDefault();

        const submissionStatus =
            document.getElementById("submissionStatus");

        try {
            const token = sessionStorage.getItem("accessToken");

            if (!token) {
                submissionStatus.textContent =
                    "Please load your dashboard and authenticate first.";
                return;
            }

            const language =
                document.getElementById("language").value;

            const topic =
                document.getElementById("topic").value.trim();

            const code =
                document.getElementById("code").value.trim();

            if (!topic || !code) {
                submissionStatus.textContent =
                    "Please enter both topic and code.";
                return;
            }

            submissionStatus.textContent =
                "Submitting your code...";

            const response = await fetch("/api/Submissions", {
                method: "POST",
                headers: {
                    "Authorization": `Bearer ${token}`,
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    language: language,
                    topic: topic,
                    code: code
                })
            });

            if (response.status === 401) {
                sessionStorage.removeItem("accessToken");

                submissionStatus.textContent =
                    "Session expired. Please authenticate again.";
                return;
            }

            if (!response.ok) {
                throw new Error(
                    `Submission failed: HTTP ${response.status}`
                );
            }

            const result = await response.json();
            // Store submission ID for AI review
            latestSubmissionId = result.submissionId;

            // Show AI review button
            document.getElementById("reviewSection").style.display = "block";

            // Clear previous review
            document.getElementById("reviewResult").replaceChildren();

            submissionStatus.textContent =
                "Code submitted successfully! Submission ID: " +
                (result.submissionId ?? "Created");

            document.getElementById("codeSubmissionForm").reset();

        } catch (error) {
            console.error("Submission error:", error);

            submissionStatus.textContent =
                "Unable to submit code. Please try again.";
        }
    });

// STEP 78: Gemini AI Code Review

document.getElementById("reviewCodeButton")
    .addEventListener("click", async function () {

        const reviewResult =
            document.getElementById("reviewResult");

        try {
            const token = sessionStorage.getItem("accessToken");

            if (!token || !latestSubmissionId) {
                reviewResult.textContent =
                    "Please submit your code first.";
                return;
            }

            reviewResult.textContent =
                "Gemini AI is reviewing your code. Please wait...";

            const response = await fetch(
                `/api/CodeReview/${latestSubmissionId}`,
                {
                    method: "POST",
                    headers: {
                        "Authorization": `Bearer ${token}`,
                        "Content-Type": "application/json"
                    }
                }
            );

            if (response.status === 401) {
                sessionStorage.removeItem("accessToken");
                reviewResult.textContent =
                    "Session expired. Please authenticate again.";
                return;
            }

            if (!response.ok) {
                throw new Error(
                    `AI review failed: HTTP ${response.status}`
                );
            }

            const result = await response.json();


            // Build the AI Review Scorecard
            reviewResult.replaceChildren();
            reviewResult.className = "review-scorecard";

            const heading = document.createElement("h3");
            heading.textContent = "Gemini AI Code Review";

            const scoreValue = Math.max(
                0,
                Math.min(100, Number(result.score) || 0)
            );

            const scoreSection = document.createElement("div");
            scoreSection.className = "score-section";

            const score = document.createElement("div");
            score.className = "score-number";
            score.textContent = `${scoreValue}/100`;

            const scoreLabel = document.createElement("p");

            if (scoreValue >= 80) {
                scoreLabel.textContent = "Excellent performance!";
            } else if (scoreValue >= 60) {
                scoreLabel.textContent = "Good effort! Keep improving.";
            } else {
                scoreLabel.textContent = "More practice will help you improve.";
            }

            const progressTrack = document.createElement("div");
            progressTrack.className = "review-progress-track";

            const progressBar = document.createElement("div");
            progressBar.className = "review-progress-bar";
            progressBar.style.width = `${scoreValue}%`;

            progressTrack.appendChild(progressBar);
            scoreSection.append(score, scoreLabel, progressTrack);

            // Helper to create safe review sections
            function createReviewSection(title, content, className) {
                const section = document.createElement("div");
                section.className = `review-feedback ${className}`;

                const sectionTitle = document.createElement("h4");
                sectionTitle.textContent = title;

                const sectionText = document.createElement("p");
                sectionText.textContent =
                    content || "No information provided.";

                section.append(sectionTitle, sectionText);
                return section;
            }

            const feedbackSection = createReviewSection(
                "Overall Feedback",
                result.feedback,
                "feedback"
            );

            const strengthsSection = createReviewSection(
                "Your Strengths",
                result.strengths,
                "strengths"
            );

            const improvementsSection = createReviewSection(
                "Areas to Improve",
                result.improvements,
                "improvements"
            );

            reviewResult.append(
                heading,
                scoreSection,
                feedbackSection,
                strengthsSection,
                improvementsSection
            );
            // Display AI-generated corrected code
            const correctedCodeSection =
                document.getElementById("correctedCodeSection");

            const correctedCode =
                document.getElementById("correctedCode");

            const correctionExplanation =
                document.getElementById("correctionExplanation");

            if (result.correctedCode && result.correctionExplanation) {

                correctedCode.textContent = result.correctedCode;

                correctionExplanation.textContent =
                    result.correctionExplanation;

                correctedCodeSection.style.display = "block";

            } else {
                correctedCodeSection.style.display = "none";
            }

            // Copy corrected code button
            document.getElementById("copyCorrectedCode").onclick =
                async function () {

                    try {
                        await navigator.clipboard.writeText(correctedCode.textContent);

                        this.textContent = "Copied!";

                    } catch (error) {
                        console.error("Copy error:", error);
                        alert("Unable to copy code. Please copy it manually.");
                    }
                };


        } catch (error) {
            console.error("AI Review Error:", error);

            reviewResult.textContent =
                "Unable to complete AI review. Please try again.";
        }
    });

// STEP 83: Coding Practice Module

const practiceQuestions = {
    "C#": {
        "Beginner": {
            question: "Write a C# program to add two numbers.",
            topic: "C# Basics",
            sampleInput: "10 20",
            expectedOutput: "30",
            explanation: "The program reads two numbers, adds them, and displays their sum.",
            constraints: "Both numbers should be integers between -1000 and 1000."
        },

        "Intermediate": {
            question: "Write a C# program to check whether a number is prime.",
            topic: "C# Logic",
            sampleInput: "7",
            expectedOutput: "Prime Number",
            explanation: "7 has exactly two factors: 1 and 7.",
            constraints: "1 <= number <= 100000"
        },


        "Advanced": {
            question: "Write a C# program to implement binary search on a sorted array.",
            topic: "C# Algorithms",
            sampleInput: "5\n10 20 30 40 50\n30",
            expectedOutput: "Element found at index 2",
            explanation: "Binary search repeatedly divides the sorted array into halves until the target element is found.",
            constraints: "Array must be sorted. 1 <= array size <= 1000."
        }


    },
    "Python": {

        "Beginner": {
            question: "Write a Python program to reverse a string.",
            topic: "Python Basics",
            sampleInput: "hello",
            expectedOutput: "olleh",
            explanation: "Reverse the characters of the given string.",
            constraints: "String length should be between 1 and 1000 characters."
        },

        "Intermediate": {
            question: "Write a Python program to find the second largest number in a list.",
            topic: "Python Logic",
            sampleInput: "5\n10 20 30 40 50",
            expectedOutput: "40",
            explanation: "Find the second largest distinct number in the list.",
            constraints: "List must contain at least two distinct integers."
        }
,

        "Advanced": {
            question: "Write a Python program to implement merge sort.",
            topic: "Python Algorithms",
            sampleInput: "5\n38 27 43 3 9",
            expectedOutput: "3 9 27 38 43",
            explanation: "Merge sort divides the array into smaller parts, sorts them, and merges them in sorted order.",
            constraints: "1 <= array size <= 1000"
        }

    },
    "Java": {

        "Beginner": {
            question: "Write a Java program to calculate the factorial of a number.",
            topic: "Java Basics",
            sampleInput: "5",
            expectedOutput: "120",
            explanation: "Factorial of 5 = 5 × 4 × 3 × 2 × 1 = 120.",
            constraints: "0 <= number <= 12"
        },


        "Intermediate": {
            question: "Write a Java program to check whether a string is a palindrome.",
            topic: "Java Logic",
            sampleInput: "madam",
            expectedOutput: "Palindrome",
            explanation: "A palindrome reads the same forward and backward. The reverse of madam is madam.",
            constraints: "String length should be between 1 and 1000 characters."
        },

        "Advanced": {
            question: "Write a Java program to implement a singly linked list and display its elements.",
            topic: "Java Data Structures",
            sampleInput: "10 20 30 40",
            expectedOutput: "10 -> 20 -> 30 -> 40 -> null",
            explanation: "Each node stores data and a reference to the next node. Traverse from the head until the next reference is null.",
            constraints: "The linked list should contain between 1 and 1000 nodes."
        }

    }
};

let currentPracticeQuestion = null;

// Load a practice question
document.getElementById("loadQuestionButton")
    .addEventListener("click", function () {

        const language =
            document.getElementById("practiceLanguage").value;

        const difficulty =
            document.getElementById("practiceDifficulty").value;

        currentPracticeQuestion =
            practiceQuestions[language][difficulty];


        const questionBox = document.getElementById("practiceQuestion");

        questionBox.replaceChildren();

        const questionTitle = document.createElement("h3");
        questionTitle.textContent = "Practice Question";

        const questionText = document.createElement("p");
        questionText.textContent =
            `Difficulty: ${difficulty} | ${currentPracticeQuestion.question}`;

        const sampleTitle = document.createElement("h4");
        sampleTitle.textContent = "Sample Test Case";

        const inputText = document.createElement("p");
        inputText.textContent =
            `Sample Input: ${currentPracticeQuestion.sampleInput}`;

        const outputText = document.createElement("p");
        outputText.textContent =
            `Expected Output: ${currentPracticeQuestion.expectedOutput}`;

        const explanationText = document.createElement("p");
        explanationText.textContent =
            `Explanation: ${currentPracticeQuestion.explanation}`;

        const constraintsText = document.createElement("p");
        constraintsText.textContent =
            `Constraints: ${currentPracticeQuestion.constraints}`;

        questionBox.append(
            questionTitle,
            questionText,
            sampleTitle,
            inputText,
            outputText,
            explanationText,
            constraintsText
        );


        document.getElementById("practiceCode").value = "";
        document.getElementById("practiceResult").textContent = "";
    });

// Submit practice solution for Gemini AI review
document.getElementById("runPracticeButton")
    .addEventListener("click", async function () {

        const resultBox =
            document.getElementById("practiceResult");

        try {
            const token = sessionStorage.getItem("accessToken");

            if (!token) {
                resultBox.textContent =
                    "Please load your dashboard and authenticate first.";
                return;
            }

            if (!currentPracticeQuestion) {
                resultBox.textContent =
                    "Please load a practice question first.";
                return;
            }

            const code =
                document.getElementById("practiceCode").value.trim();

            if (!code) {
                resultBox.textContent =
                    "Please write your solution first.";
                return;
            }

            const language =
                document.getElementById("practiceLanguage").value;

            resultBox.textContent =
                "Submitting your solution for AI review...";

            const submissionResponse = await fetch("/api/Submissions", {
                method: "POST",
                headers: {
                    "Authorization": `Bearer ${token}`,
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    language: language,
                    topic: currentPracticeQuestion.topic,
                    code: code
                })
            });

            if (!submissionResponse.ok) {
                throw new Error(
                    `Submission failed: HTTP ${submissionResponse.status}`
                );
            }

            const submission =
                await submissionResponse.json();

            const reviewResponse = await fetch(
                `/api/CodeReview/${submission.submissionId}`,
                {
                    method: "POST",
                    headers: {
                        "Authorization": `Bearer ${token}`,
                        "Content-Type": "application/json"
                    }
                }
            );

            if (!reviewResponse.ok) {
                throw new Error(
                    `AI review failed: HTTP ${reviewResponse.status}`
                );
            }

            const review = await reviewResponse.json();

            resultBox.replaceChildren();

            const heading = document.createElement("h3");
            heading.textContent =
                `Gemini AI Score: ${review.score}/100`;

            const feedback = document.createElement("p");
            feedback.textContent =
                `Feedback: ${review.feedback}`;

            const strengths = document.createElement("p");
            strengths.textContent =
                `Strengths: ${review.strengths}`;

            const improvements = document.createElement("p");
            improvements.textContent =
                `Improvements: ${review.improvements}`;

            resultBox.append(
                heading,
                feedback,
                strengths,
                improvements
            );

            // Refresh dashboard statistics and learning progress
            if (typeof loadDashboard === "function") {
                await loadDashboard();
            }

        } catch (error) {
            console.error("Practice error:", error);

            resultBox.textContent =
                "Unable to review your solution. Please try again.";
        }
    });

// STEP 86: Load Practice History

async function loadPracticeHistory() {
    const historyContainer =
        document.getElementById("practiceHistoryList");

    try {
        const token = sessionStorage.getItem("accessToken");

        if (!token) {
            historyContainer.textContent =
                "Please authenticate first.";
            return;
        }

        historyContainer.textContent =
            "Loading practice history...";

        const response = await fetch("/api/PracticeHistory", {
            method: "GET",
            headers: {
                "Authorization": `Bearer ${token}`,
                "Content-Type": "application/json"
            }
        });

        if (response.status === 401) {
            sessionStorage.removeItem("accessToken");
            historyContainer.textContent =
                "Session expired. Please authenticate again.";
            return;
        }

        if (!response.ok) {
            throw new Error(`HTTP ${response.status}`);
        }

        const history = await response.json();

        document.getElementById("practiceAttempts").textContent =
            history.length;

        const average = history.length
            ? history.reduce((total, item) => total + item.score, 0) /
            history.length
            : 0;

        document.getElementById("practiceAverage").textContent =
            average.toFixed(2) + "/100";

        historyContainer.replaceChildren();

        if (history.length === 0) {
            historyContainer.textContent =
                "No reviewed practice submissions found.";
            return;
        }

        history.forEach(item => {
            const card = document.createElement("div");
            card.className = "submission-item";

            const details = document.createElement("h3");
            details.textContent =
                `Submission #${item.submissionId}`;

            const topic = document.createElement("p");
            topic.textContent =
                `Topic: ${item.topic || "General"}`;

            const language = document.createElement("p");
            language.textContent =
                `Language: ${item.language}`;

            const score = document.createElement("p");
            score.textContent =
                `AI Review Score: ${item.score}/100`;

            const date = document.createElement("p");
            date.textContent =
                `Reviewed: ${new Date(item.reviewedAt).toLocaleString()}`;

            card.append(details, topic, language, score, date);
            historyContainer.appendChild(card);
        });

    } catch (error) {
        console.error("Practice History Error:", error);

        historyContainer.textContent =
            "Unable to load practice history.";
    }
}

// STEP 91: Logout Functionality

// Refresh Dashboard button
document.getElementById("refreshDashboard")
    .addEventListener("click", function () {
        loadDashboard();
    });


// Logout button
document.getElementById("logoutButton")
    .addEventListener("click", function () {

        const confirmLogout = confirm(
            "Are you sure you want to logout?"
        );

        if (!confirmLogout) {
            return;
        }

        // Clear authentication and student information
        sessionStorage.removeItem("accessToken");
        sessionStorage.removeItem("studentName");
        sessionStorage.removeItem("studentEmail");

        alert("You have been logged out successfully.");

        // Redirect to login page
        window.location.replace("/login.html");
    });

// ==========================================
// STEP 102: AUTOMATIC DASHBOARD LOADING
// ==========================================

document.addEventListener("DOMContentLoaded", function () {

    const token = sessionStorage.getItem("accessToken");

    if (token) {
        loadDashboard();
    } else {
        window.location.replace("/login.html");
    }

    const loadButton = document.getElementById("loadDashboardButton");

    if (loadButton) {
        loadButton.addEventListener("click", loadDashboard);
    }
    // Active dashboard navigation highlighting
    const navLinks = document.querySelectorAll(".dashboard-nav a");

    const sections = Array.from(navLinks)
        .map(link => document.querySelector(link.getAttribute("href")))
        .filter(section => section !== null);

    function updateActiveNavigation() {
        let currentSection = "";

        sections.forEach(section => {
            const position = section.getBoundingClientRect().top;

            if (position <= 150) {
                currentSection = section.id;
            }
        });

        navLinks.forEach(link => {
            link.classList.toggle(
                "active",
                link.getAttribute("href") === `#${currentSection}`
            );
        });
    }

    window.addEventListener("scroll", updateActiveNavigation);
    updateActiveNavigation();
});

// ==========================================
// STEP 101: EDIT STUDENT PROFILE
// ==========================================

// Open Edit Profile form
document.getElementById("editProfileButton")
    .addEventListener("click", function () {

        // Get existing profile information
        const fullName =
            document.getElementById("profileFullName").textContent;

        const email =
            document.getElementById("profileEmail").textContent;

        // Fill the form with existing values
        document.getElementById("editFullName").value = fullName;
        document.getElementById("editEmail").value = email;

        // Show edit form
        document.getElementById("profileDisplay").style.display = "none";

        document.getElementById("editProfileButton").style.display = "none";

        document.getElementById("editProfileForm").style.display = "block";

        document.getElementById("profileUpdateMessage").textContent = "";
    });


// Cancel Edit Profile
document.getElementById("cancelProfileButton")
    .addEventListener("click", function () {

        document.getElementById("editProfileForm").style.display = "none";

        document.getElementById("profileDisplay").style.display = "grid";

        document.getElementById("editProfileButton").style.display = "inline-block";

        document.getElementById("profileUpdateMessage").textContent = "";
    });


// Save Updated Profile
document.getElementById("editProfileForm")
    .addEventListener("submit", async function (event) {

        event.preventDefault();

        const message =
            document.getElementById("profileUpdateMessage");

        const saveButton =
            document.getElementById("saveProfileButton");

        try {

            const token = sessionStorage.getItem("accessToken");

            if (!token) {
                window.location.replace("/login.html");
                return;
            }

            const fullName =
                document.getElementById("editFullName").value.trim();

            const email =
                document.getElementById("editEmail").value.trim();

            if (!fullName || !email) {
                message.textContent =
                    "Please enter both name and email.";

                message.style.color = "red";
                return;
            }

            saveButton.disabled = true;
            saveButton.textContent = "Saving...";

            message.textContent = "Updating your profile...";
            message.style.color = "#4056b4";

            const response = await fetch("/api/Dashboard/profile", {
                method: "PUT",
                headers: {
                    "Authorization": `Bearer ${token}`,
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    fullName: fullName,
                    email: email
                })
            });

            const result = await response.json();

            if (response.status === 401) {
                sessionStorage.removeItem("accessToken");
                sessionStorage.removeItem("studentName");
                sessionStorage.removeItem("studentEmail");

                window.location.replace("/login.html");
                return;
            }

            if (!response.ok) {
                throw new Error(
                    result.message || "Unable to update profile."
                );
            }

            // Update profile information on the page
            document.getElementById("profileFullName").textContent =
                result.student.fullName;

            document.getElementById("profileEmail").textContent =
                result.student.email;

            // Update session display information
            sessionStorage.setItem(
                "studentName",
                result.student.fullName
            );

            sessionStorage.setItem(
                "studentEmail",
                result.student.email
            );

            // Hide edit form
            document.getElementById("editProfileForm").style.display = "none";

            document.getElementById("profileDisplay").style.display = "grid";

            document.getElementById("editProfileButton").style.display =
                "inline-block";

            message.textContent = "Profile updated successfully!";

            message.style.color = "green";

        } catch (error) {

            console.error("Profile Update Error:", error);

            message.textContent = error.message;

            message.style.color = "red";

        } finally {

            saveButton.disabled = false;
            saveButton.textContent = "Save Changes";
        }
    });

document.getElementById("changePasswordForm").addEventListener("submit", async function (event) {
    event.preventDefault();

    const currentPassword = document.getElementById("currentPassword").value;
    const newPassword = document.getElementById("newPassword").value;
    const confirmPassword = document.getElementById("confirmPassword").value;

    const message = document.getElementById("passwordUpdateMessage");
    const button = document.getElementById("changePasswordButton");
    const token = sessionStorage.getItem("accessToken");

    message.textContent = "";

    if (newPassword.length < 8) {
        message.textContent = "New password must contain at least 8 characters.";
        return;
    }

    if (newPassword !== confirmPassword) {
        message.textContent = "New password and confirmation do not match.";
        return;
    }

    if (!token) {
        window.location.replace("/login.html");
        return;
    }

    button.disabled = true;
    button.textContent = "Updating...";

    try {
        const response = await fetch("/api/Dashboard/change-password", {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                "Authorization": `Bearer ${token}`
            },
            body: JSON.stringify({
                currentPassword: currentPassword,
                newPassword: newPassword,
                confirmPassword: confirmPassword
            })
        });

        const result = await response.json();

        if (response.status === 401) {
            sessionStorage.clear();
            window.location.replace("/login.html");
            return;
        }

        if (!response.ok) {
            throw new Error(result.message || "Unable to change password.");
        }

        message.textContent = "Password changed successfully!";
        message.style.color = "green";

        document.getElementById("changePasswordForm").reset();

    } catch (error) {
        message.textContent = error.message;
        message.style.color = "red";
    } finally {
        button.disabled = false;
        button.textContent = "Update Password";
    }
});


/* ==================================
   LANGUAGE-SPECIFIC STARTER TEMPLATES
================================== */

const starterTemplates = {
    "C#": `using System;

class Program
{
    static void Main()
    {
        // Write your code here

        Console.WriteLine("Hello, CodeMentorAI!");
    }
}`,

    "Python": `# Write your Python code here

def main():
    print("Hello, CodeMentorAI!")

if __name__ == "__main__":
    main()`,

    "Java": `public class Main {
    public static void main(String[] args) {

        // Write your Java code here

        System.out.println("Hello, CodeMentorAI!");
    }
}`,

    "C++": `#include <iostream>
using namespace std;

int main() {

    // Write your C++ code here

    cout << "Hello, CodeMentorAI!" << endl;

    return 0;
}`,

    "JavaScript": `// Write your JavaScript code here

function main() {
    console.log("Hello, CodeMentorAI!");
}

main();`
};

document.getElementById("loadStarterTemplate")
    .addEventListener("click", function () {

        const language =
            document.getElementById("language").value;

        const codeEditor =
            document.getElementById("code");

        if (codeEditor.value.trim() !== "") {
            const shouldReplace = confirm(
                "This will replace your existing code. Continue?"
            );

            if (!shouldReplace) {
                return;
            }
        }

        codeEditor.value = starterTemplates[language] || "";

        codeEditor.focus();

        document.getElementById("submissionStatus")
            .textContent = `${language} starter code loaded.`;
    });


// STEP: Run AI Corrected Code using Judge0

document.getElementById("runCorrectedCode")
    .addEventListener("click", async function () {

        const runButton = this;

        const correctedCode =
            document.getElementById("correctedCode").textContent;

        const executionResult =
            document.getElementById("executionResult");

        const executionStatus =
            document.getElementById("executionStatus");

        const executionOutput =
            document.getElementById("executionOutput");

        const executionError =
            document.getElementById("executionError");

        const executionDetails =
            document.getElementById("executionDetails");

        try {
            const token = sessionStorage.getItem("accessToken");

            if (!token) {
                alert("Please log in again.");
                return;
            }

            if (!correctedCode.trim()) {
                alert("No corrected code is available.");
                return;
            }

            const language = document.getElementById("executionLanguage").value;

            const input =
                document.getElementById("executionInput").value;

            executionResult.style.display = "block";

            executionStatus.textContent = "Executing your code...";

            executionOutput.textContent = "";
            executionError.textContent = "";
            executionDetails.textContent = "";

            runButton.disabled = true;
            runButton.textContent = "Running...";

            const response = await fetch("/api/CodeExecution/run", {
                method: "POST",
                headers: {
                    "Authorization": `Bearer ${token}`,
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    language: language,
                    code: correctedCode,
                    input: input
                })
            });

            const result = await response.json();

            if (!response.ok) {
                throw new Error(
                    result.message || "Code execution failed."
                );
            }

            executionStatus.textContent =
                "Status: " + result.status;

            executionOutput.textContent =
                result.output || "No output produced.";

            const errors = [
                result.compilationOutput,
                result.error
            ].filter(Boolean);

            executionError.textContent =
                errors.length > 0
                    ? errors.join("\n")
                    : "No errors.";

            executionDetails.textContent =
                `Execution Time: ${result.executionTime ?? "N/A"} seconds | ` +
                `Memory: ${result.memoryUsed ?? "N/A"} KB`;

        } catch (error) {
            console.error("Code Execution Error:", error);

            executionStatus.textContent = "Execution Failed";

            executionError.textContent = error.message;

        } finally {
            runButton.disabled = false;
            runButton.textContent = "▶ Run Corrected Code";
        }
    });

// ==========================================
// CODING PRACTICE KEYBOARD SHORTCUTS
// ==========================================


// ==========================================
// CODING PRACTICE KEYBOARD SHORTCUTS
// ==========================================

(function initializePracticeShortcuts() {

    function attachShortcuts() {

        const editor = document.getElementById("practiceCode");
        const runButton = document.getElementById("runPracticeButton");

        if (!editor || !runButton) {
            console.error("Practice editor or button not found.");
            return;
        }

        // Prevent duplicate initialization
        if (document.body.dataset.practiceShortcuts === "true") {
            return;
        }

        document.body.dataset.practiceShortcuts = "true";

        // TAB: Insert four spaces
        editor.addEventListener("keydown", function (event) {

            if (event.key === "Tab") {
                event.preventDefault();

                const start = editor.selectionStart;
                const end = editor.selectionEnd;

                editor.setRangeText("    ", start, end, "end");
            }
        });

        // CTRL + ENTER: Run practice solution
        document.addEventListener("keydown", function (event) {

            if (
                event.ctrlKey &&
                event.key === "Enter" &&
                event.target === editor
            ) {
                event.preventDefault();

                console.log("Ctrl + Enter detected!");

                runButton.click();
            }
        });

        console.log("Practice keyboard shortcuts initialized.");
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", attachShortcuts);
    } else {
        attachShortcuts();
    }

})();

// ==========================================
// BACK TO TOP BUTTON
// ==========================================

(function initializeBackToTop() {

    function attachBackToTop() {

        const button = document.getElementById("backToTop");

        if (!button) return;

        // Show button after scrolling down
        window.addEventListener("scroll", function () {

            button.style.display =
                window.scrollY > 300 ? "flex" : "none";

        });

        // Smoothly scroll to page top
        button.addEventListener("click", function () {

            window.scrollTo({
                top: 0,
                behavior: "smooth"
            });

        });

    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", attachBackToTop);
    } else {
        attachBackToTop();
    }

})();

/* =====================================
   DASHBOARD QUICK SEARCH
===================================== */

(function initializeDashboardSearch() {

    function setupSearch() {

        const searchInput =
            document.getElementById("dashboardSearch");

        const searchResults =
            document.getElementById("searchResults");

        if (!searchInput || !searchResults) return;

        const sections = [
            {
                name: "Overview",
                keywords: "overview dashboard statistics",
                id: "overview"
            },
            {
                name: "Submit Code",
                keywords: "submit code programming submission",
                id: "code-workspace"
            },
            {
                name: "Coding Practice",
                keywords: "practice questions coding exercises",
                id: "practice-section"
            },
            {
                name: "My Progress",
                keywords: "progress skills learning",
                id: "progress-section"
            },
            {
                name: "Analytics",
                keywords: "analytics performance scores reviews",
                id: "analytics-section"
            },
            {
                name: "Submission History",
                keywords: "history previous submissions",
                id: "submissions-section"
            }
        ];

        searchInput.addEventListener("input", function () {

            const query = searchInput.value.trim().toLowerCase();

            searchResults.replaceChildren();

            if (!query) {
                searchResults.classList.remove("active");
                return;
            }

            const matches = sections.filter(section =>
                `${section.name} ${section.keywords}`
                    .toLowerCase()
                    .includes(query)
            );

            if (matches.length === 0) {
                const message = document.createElement("div");
                message.className = "search-result-item";
                message.textContent = "No matching sections found.";

                searchResults.appendChild(message);
            } else {
                matches.forEach(section => {

                    const button = document.createElement("button");

                    button.type = "button";
                    button.className = "search-result-item";
                    button.textContent = section.name;

                    button.addEventListener("click", function () {

                        const target =
                            document.getElementById(section.id);

                        if (target) {
                            target.scrollIntoView({
                                behavior: "smooth",
                                block: "start"
                            });
                        }

                        searchInput.value = "";
                        searchResults.replaceChildren();
                        searchResults.classList.remove("active");
                    });

                    searchResults.appendChild(button);
                });
            }

            searchResults.classList.add("active");
        });

        // Close results when clicking outside
        document.addEventListener("click", function (event) {

            if (!event.target.closest(".dashboard-search")) {
                searchResults.classList.remove("active");
            }
        });

        // Escape key closes results
        searchInput.addEventListener("keydown", function (event) {

            if (event.key === "Escape") {
                searchResults.classList.remove("active");
                searchInput.value = "";
            }
        });

        console.log("Dashboard Quick Search initialized.");
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", setupSearch);
    } else {
        setupSearch();
    }

})();

/* =====================================
   DARK MODE / LIGHT MODE TOGGLE
===================================== */

(function initializeThemeToggle() {

    function setupThemeToggle() {

        const themeButton =
            document.getElementById("themeToggle");

        if (!themeButton) return;

        // Restore previously selected theme
        const savedTheme = localStorage.getItem("codementor-theme");

        if (savedTheme === "dark") {
            document.body.classList.add("dark-mode");
            themeButton.textContent = "☀️ Light Mode";
        } else {
            document.body.classList.remove("dark-mode");
            themeButton.textContent = "🌙 Dark Mode";
        }

        // Switch theme when clicked
        themeButton.addEventListener("click", function () {

            document.body.classList.toggle("dark-mode");

            const isDark =
                document.body.classList.contains("dark-mode");

            localStorage.setItem(
                "codementor-theme",
                isDark ? "dark" : "light"
            );

            themeButton.textContent =
                isDark ? "☀️ Light Mode" : "🌙 Dark Mode";
            applyChartTheme();
        });

    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", setupThemeToggle);
    } else {
        setupThemeToggle();
    }

})();


