USE AIFreelanceDB;

INSERT INTO dbo.Skills (SkillName, Description)

SELECT v.SkillName, v.Description

FROM (VALUES

    ('Machine Learning', 'Development of machine learning models'),
    ('Deep Learning', 'Neural networks and deep learning models'),
    ('Natural Language Processing', 'Processing and understanding human language'),
    ('Computer Vision', 'Image and video analysis'),
    ('Generative AI', 'Development of generative AI applications'),
    ('Data Analytics', 'Analysis and interpretation of data'),
    ('Data Science', 'Statistical analysis and predictive modelling'),
    ('AI Chatbot Development', 'Development of intelligent chatbots'),
    ('Prompt Engineering', 'Designing effective AI prompts'),
    ('MLOps', 'Deployment and management of machine learning models')

) AS v(SkillName, Description)

WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.Skills s
    WHERE s.SkillName = v.SkillName
);