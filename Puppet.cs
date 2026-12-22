using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace skgo;

/// <summary>Front and back are as seen by the player: front parts are drawn over the torso.</summary>
public enum PuppetPart { Torso, Head, FrontArm, BackArm, FrontLeg, BackLeg }

/// <summary>
/// How far each part is turned from how it was drawn, in degrees. Positive turns clockwise for a
/// character facing right, so a torso leans forward, and mirrors for one facing left. All zero is
/// the original drawing.
/// </summary>
/// <param name="TorsoShift">
/// Moves the torso and everything attached to it, in canvas pixels: X is forward, Y is down. The
/// legs stay where they are.
/// </param>
public readonly record struct PuppetPose(
    float Torso = 0, float Head = 0, float FrontArm = 0, float BackArm = 0, float FrontLeg = 0, float BackLeg = 0,
    Vector2 TorsoShift = default)
{
    /// <summary>A pose part of the way between two others: 0 is the first and 1 the second.</summary>
    public static PuppetPose Lerp(in PuppetPose from, in PuppetPose to, float amount) => new(
        MathHelper.Lerp(from.Torso, to.Torso, amount),
        MathHelper.Lerp(from.Head, to.Head, amount),
        MathHelper.Lerp(from.FrontArm, to.FrontArm, amount),
        MathHelper.Lerp(from.BackArm, to.BackArm, amount),
        MathHelper.Lerp(from.FrontLeg, to.FrontLeg, amount),
        MathHelper.Lerp(from.BackLeg, to.BackLeg, amount),
        Vector2.Lerp(from.TorsoShift, to.TorsoShift, amount));

    public float Degrees(PuppetPart part) => part switch
    {
        PuppetPart.Torso => Torso,
        PuppetPart.Head => Head,
        PuppetPart.FrontArm => FrontArm,
        PuppetPart.BackArm => BackArm,
        PuppetPart.FrontLeg => FrontLeg,
        PuppetPart.BackLeg => BackLeg,
        _ => throw new ArgumentOutOfRangeException(nameof(part)),
    };
}

/// <summary>Where a puppet stands: its feet and size in world pixels, and which way it faces.</summary>
public readonly record struct PuppetPlacement(Vector2 Feet, float Height, bool FacesRight);

/// <summary>
/// A character made of separate images, each turning around its own pivot. Every image is on the
/// same size of canvas, facing right with the feet on the bottom row, so the parts line up without
/// offsets. Pivots are in pixels on that canvas.
/// </summary>
public sealed class Puppet
{
    /// <param name="Parent">The part that carries this one along when it turns, or null.</param>
    private sealed record Joint(PuppetPart Part, string Image, Vector2 Pivot, PuppetPart? Parent);

    /// <summary>In drawing order, from back to front.</summary>
    /// <remarks>The legs have no parent, so the feet stay on the floor when the torso leans.</remarks>
    private static readonly Joint[] Joints =
    [
        new(PuppetPart.BackArm, "b arm", new Vector2(86, 54), PuppetPart.Torso),
        new(PuppetPart.BackLeg, "b leg", new Vector2(77, 97), null),
        new(PuppetPart.Torso, "torso", new Vector2(66, 95), null),
        new(PuppetPart.FrontLeg, "f leg", new Vector2(44, 97), null),
        new(PuppetPart.Head, "head", new Vector2(80, 45), PuppetPart.Torso),
        new(PuppetPart.FrontArm, "f arm", new Vector2(65, 53), PuppetPart.Torso),
    ];

    /// <summary>In the same order as <see cref="Joints"/>.</summary>
    private readonly Texture2D[] _images;
    private readonly Vector2 _canvas;

    public Puppet(ContentManager content)
    {
        _images = Array.ConvertAll(Joints, joint => content.Load<Texture2D>(joint.Image));
        _canvas = new Vector2(_images[0].Width, _images[0].Height);
        foreach (Texture2D image in _images)
        {
            if (image.Width != _canvas.X || image.Height != _canvas.Y)
                throw new InvalidOperationException($"'{image.Name}' must be the same size as the other puppet parts.");
        }
    }

    public void Draw(SpriteBatch spriteBatch, in PuppetPose pose, in PuppetPlacement placement, Color tint)
    {
        SpriteEffects flip = placement.FacesRight ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
        for (int i = 0; i < Joints.Length; i++)
        {
            Joint joint = Joints[i];
            (Vector2 position, float angle) = Turn(joint, pose);
            // Flipping mirrors the image but not the origin, so that is mirrored here.
            Vector2 origin = placement.FacesRight ? joint.Pivot : new Vector2(_canvas.X - joint.Pivot.X, joint.Pivot.Y);
            spriteBatch.Draw(_images[i], ToWorld(position, placement), null, tint,
                placement.FacesRight ? angle : -angle, origin, placement.Height / _canvas.Y, flip, 0f);
        }
    }

    /// <summary>Debug: marks every pivot where it currently is.</summary>
    public void DrawPivots(SpriteBatch spriteBatch, Texture2D pixel, in PuppetPose pose, in PuppetPlacement placement)
    {
        foreach (Joint joint in Joints)
        {
            Point centre = ToWorld(Turn(joint, pose).Position, placement).ToPoint();
            spriteBatch.Draw(pixel, new Rectangle(centre.X - 3, centre.Y - 3, 7, 7), Color.Black);
            spriteBatch.Draw(pixel, new Rectangle(centre.X - 2, centre.Y - 2, 5, 5), Color.White);
        }
    }

    /// <summary>Where a part's pivot ends up on the canvas, and its total turn in radians, after its parents have moved it.</summary>
    private static (Vector2 Position, float Angle) Turn(Joint joint, in PuppetPose pose)
    {
        float angle = MathHelper.ToRadians(pose.Degrees(joint.Part));
        if (joint.Parent is not PuppetPart parentPart)
            return (joint.Part == PuppetPart.Torso ? joint.Pivot + pose.TorsoShift : joint.Pivot, angle);

        Joint parent = Array.Find(Joints, other => other.Part == parentPart);
        (Vector2 parentPosition, float parentAngle) = Turn(parent, pose);
        Vector2 offset = Vector2.Transform(joint.Pivot - parent.Pivot, Matrix.CreateRotationZ(parentAngle));
        return (parentPosition + offset, parentAngle + angle);
    }

    private Vector2 ToWorld(Vector2 onCanvas, in PuppetPlacement placement)
    {
        Vector2 fromFeet = (onCanvas - new Vector2(_canvas.X / 2f, _canvas.Y)) * (placement.Height / _canvas.Y);
        if (!placement.FacesRight) fromFeet.X = -fromFeet.X;
        return placement.Feet + fromFeet;
    }
}
