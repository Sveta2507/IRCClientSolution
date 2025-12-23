using System;
using System.Collections.Generic;
using System.Text;

namespace IRCClient.Data
{
    public class Channel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Topic { get; set; }
        public DateTime CreatedAt { get; set; }
        public int CreatorId { get; set; }
        public int UserCount { get; set; }
    }
}

// SQL Scripts for Database Creation:
/*
CREATE TABLE Users (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Username NVARCHAR(50) NOT NULL UNIQUE,
    Nickname NVARCHAR(50) NOT NULL,
    RegisteredAt DATETIME NOT NULL,
    IsOnline BIT NOT NULL DEFAULT 0
);

CREATE TABLE Channels (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Name NVARCHAR(50) NOT NULL UNIQUE,
    Topic NVARCHAR(255),
    CreatedAt DATETIME NOT NULL,
    CreatorId INT NOT NULL,
    UserCount INT NOT NULL DEFAULT 0,
    FOREIGN KEY (CreatorId) REFERENCES Users(Id)
);

CREATE TABLE Messages (
    Id INT PRIMARY KEY IDENTITY(1,1),
    UserId INT NOT NULL,
    ChannelId INT NOT NULL,
    Content NVARCHAR(MAX) NOT NULL,
    Timestamp DATETIME NOT NULL,
    FOREIGN KEY (UserId) REFERENCES Users(Id),
    FOREIGN KEY (ChannelId) REFERENCES Channels(Id)
);

CREATE TABLE ChannelUsers (
    ChannelId INT NOT NULL,
    UserId INT NOT NULL,
    JoinedAt DATETIME NOT NULL,
    PRIMARY KEY (ChannelId, UserId),
    FOREIGN KEY (ChannelId) REFERENCES Channels(Id),
    FOREIGN KEY (UserId) REFERENCES Users(Id)
); */