namespace AegisSeeker.Core;

public sealed record AegisAlert(
    string Title,
    string Source,
    DateTimeOffset ObservedAt,
    string Observation,
    string WhatItMayMean,
    string Limitations,
    string SuggestedNextStep);
